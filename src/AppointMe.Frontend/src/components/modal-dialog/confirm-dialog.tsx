import type { IModalProps } from './context';
import { Button } from '@/components/ui/button';
import {
    Dialog,
    DialogContent,
    DialogDescription,
    DialogFooter,
    DialogHeader,
    DialogTitle,
} from '@/components/ui/dialog';
import type { ReactNode } from 'react';

interface ConfirmDialogProps extends IModalProps<boolean> {
    title: string;
    description?: string;
    confirmLabel?: string;
    cancelLabel?: string;
    children?: ReactNode;
}

export const ConfirmDialog = ({
    resolve,
    visible,
    title,
    description,
    confirmLabel = 'Confirm',
    cancelLabel = 'Cancel',
    children,
}: ConfirmDialogProps) => (
    <Dialog open={visible} onOpenChange={open => !open && resolve(false)}>
        <DialogContent>
            <DialogHeader>
                <DialogTitle>{title}</DialogTitle>
                {description && <DialogDescription>{description}</DialogDescription>}
            </DialogHeader>
            {children}
            <DialogFooter>
                <Button variant='outline' onClick={() => resolve(false)}>
                    {cancelLabel}
                </Button>
                <Button variant='destructive' onClick={() => resolve(true)}>
                    {confirmLabel}
                </Button>
            </DialogFooter>
        </DialogContent>
    </Dialog>
);
