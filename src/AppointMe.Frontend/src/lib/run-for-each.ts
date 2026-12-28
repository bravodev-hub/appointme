import { errorMessage } from './api-error';
import { toast } from '@/components/ui/toast';

interface RunForEachOptions<TItem> {
    nameOf: (item: TItem) => string;
    success: string;
    failure: (failedCount: number) => string;
}

/**
 * Runs an action for every item, also when it fails for some of them. Shows one toast for all, and returns the items
 * it failed for.
 */
export const runForEach = async <TItem>(
    items: TItem[],
    action: (item: TItem) => Promise<unknown>,
    { nameOf, success, failure }: RunForEachOptions<TItem>,
): Promise<TItem[]> => {
    const results = await Promise.allSettled(items.map(action));
    const failed = items.filter((_, index) => results[index]?.status === 'rejected');
    const reasons = results.filter(result => result.status === 'rejected').map(result => errorMessage(result.reason));

    if (failed.length === 0) {
        toast.add({ type: 'success', title: success });
    } else {
        toast.add({
            type: 'error',
            title: `${failure(failed.length)}: ${failed.map(nameOf).join(', ')}`,
            description: [...new Set(reasons)].join(' '),
        });
    }

    return failed;
};
