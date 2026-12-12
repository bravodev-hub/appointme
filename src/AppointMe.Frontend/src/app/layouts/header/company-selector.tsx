import { useCurrentCompany, useCurrentUser } from '@/components/auth';
import { Button } from '@/components/ui';
import {
    Combobox,
    ComboboxContent,
    ComboboxEmpty,
    ComboboxInput,
    ComboboxItem,
    ComboboxList,
    ComboboxTrigger,
    ComboboxValue,
} from '@/components/ui/combobox';

export const CompanySelector = () => {
    const { companies } = useCurrentUser();
    const { currentCompany, setCurrentCompany } = useCurrentCompany();
    type Company = NonNullable<typeof companies>[number];

    return (
        <Combobox
            items={companies ?? []}
            value={currentCompany}
            onValueChange={async (company: Company | null) => {
                if (company && company.companyId !== currentCompany.companyId) {
                    await setCurrentCompany(company.companyId);
                }
            }}
            itemToStringLabel={(company: Company) => company.companyName}
            isItemEqualToValue={(company: Company, selected: Company) => company.companyId === selected.companyId}
        >
            <ComboboxTrigger render={<Button variant='outline' size='sm' className='gap-2' />}>
                <span className='truncate'>
                    <ComboboxValue />
                </span>
            </ComboboxTrigger>
            <ComboboxContent align='end' className='w-56'>
                <ComboboxInput showTrigger={false} placeholder='Search companies...' />
                <ComboboxEmpty>No companies found.</ComboboxEmpty>
                <ComboboxList>
                    {(company: Company) => (
                        <ComboboxItem key={company.companyId} value={company}>
                            {company.companyName}
                        </ComboboxItem>
                    )}
                </ComboboxList>
            </ComboboxContent>
        </Combobox>
    );
};
