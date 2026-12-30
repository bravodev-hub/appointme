import { describeError } from './describe-error';
import { AxiosError, AxiosHeaders } from 'axios';
import { expect, test } from 'vite-plus/test';

const answer = (status: number, data: unknown) => {
    const config = { method: 'get', url: '/api/v1/customers/1', headers: new AxiosHeaders() };
    return new AxiosError('Request failed', undefined, config, undefined, {
        status,
        data,
        statusText: '',
        headers: {},
        config,
    });
};

const thrownWith = (stack: string) => Object.assign(new TypeError('Broken'), { stack });

const EXCEPTION = `System.InvalidOperationException: Outer
 ---> System.Exception: Inner
   at Dapper.SqlMapper.QueryAsync[T](IDbConnection cnn) in /_/Dapper/SqlMapper.Async.cs:line 489
   at AppointMe.Crm.Customers.Database.CustomersRepository.GetById(CustomerId customerId) in /src/CustomersRepository.cs:line 40
   --- End of inner exception stack trace ---
   at AppointMe.Crm.Customers.GetCustomerById.GetCustomerByIdQueryHandler.HandleAsync(GetCustomerByIdQuery query)
   at AppointMe.Crm.Customers.GetCustomerById.GetCustomerByIdEndpoint.GetCustomerById(IMessageBus bus) in C:\\src\\GetCustomerByIdEndpoint.cs:line 16`;

const ownFrames = (error: unknown) => describeError(error).trace.flatMap(({ frame }) => frame ?? []);

test.each([
    ['macOS and Linux', EXCEPTION],
    ['Windows', EXCEPTION.replaceAll('\n', '\r\n')],
])('should find our own code in an exception of the API on %s', (_, exception) => {
    const error = answer(500, { traceId: '00-1', exception });
    const { request, message, trace, full } = describeError(error);

    expect(request).toEqual({ address: 'GET /api/v1/customers/1', status: 500 });
    expect(message).toContain('System.InvalidOperationException: Outer');
    expect(message).toContain('System.Exception: Inner');
    expect(trace).toHaveLength(5);
    expect(ownFrames(error)).toEqual([
        { method: 'CustomersRepository.GetById', file: '/src/CustomersRepository.cs', line: '40' },
        { method: 'GetCustomerByIdEndpoint.GetCustomerById', file: 'C:\\src\\GetCustomerByIdEndpoint.cs', line: '16' },
    ]);
    expect(full).toBe(`GET /api/v1/customers/1 500\nTrace: 00-1\n\n${exception}`);
});

test('should show why the API refused a request', () => {
    const error = answer(400, { title: 'Bad Request', detail: 'The id is wrong.' });

    expect(describeError(error).message).toBe('Bad Request: The id is wrong.');
    expect(ownFrames(error)).toEqual([]);
});

test.each([
    [
        'Chrome',
        `TypeError: Broken
    at Team (https://localhost:5173/src/app/team/team.tsx?t=1:44:41)
    at renderWithHooks (https://localhost:5173/node_modules/.vite/deps/react-dom_client.js?v=1:4398:19)`,
    ],
    [
        'Firefox',
        `Team@https://localhost:5173/src/app/team/team.tsx?t=1:44:41
renderWithHooks@https://localhost:5173/node_modules/.vite/deps/react-dom_client.js?v=1:4398:19`,
    ],
])('should find our own code in a stack trace of %s', (_, stack) => {
    const error = thrownWith(stack);
    const { message, trace, full } = describeError(error);

    expect(message).toBe('TypeError: Broken');
    expect(trace).toHaveLength(2);
    expect(ownFrames(error)).toEqual([{ method: 'Team', file: 'src/app/team/team.tsx' }]);
    expect(full.split('\n')).toHaveLength(3);
});
