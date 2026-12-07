import {
    Button,
    Dialog,
    DialogActions,
    DialogContent,
    DialogTitle,
    FormControl,
    InputLabel,
    MenuItem,
    Select,
    Typography
} from '@mui/material';
import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';

export type SendTransportOrderTruck = {
    id: string;
    plate: string;
};

export type SendTransportOrderModalOrder = {
    orderId: string;
    orderNumber?: string;
    version: number;
    vehiclePlate?: string | null;
};

type SendTransportOrderModalProps = {
    open: boolean;
    order: SendTransportOrderModalOrder | null;
    trucks: SendTransportOrderTruck[];
    onClose: () => void;
};

export default function SendTransportOrderModal({
    open,
    order,
    trucks,
    onClose
}: SendTransportOrderModalProps) {
    const { t } = useTranslation();
    const [vehiclePlate, setVehiclePlate] = useState('');

    useEffect(() => {
        if (!open) {
            return;
        }
        setVehiclePlate(order?.vehiclePlate ?? '');
    }, [open, order]);

    const handleConfirm = async () => {
        try {
            await fetch(`v1/transport-orders/${order.orderId}/send`, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({
                    vehiclePlate,
                    version: order.version
                })
            });
            onClose();
        } catch {
            onClose();
        }
    };

    return (
        <Dialog
            open={open}
            onClose={onClose}
            slotProps={{ paper: { sx: { width: '100%', maxWidth: { xs: '95%', sm: '420px' } } } }}
        >
            <DialogTitle component={Typography} variant="h2">
                {t('planning.orders.integration.send')}
            </DialogTitle>
            <DialogContent sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
                <FormControl fullWidth>
                    <InputLabel>{t('planning.fleet.fields.plate')}</InputLabel>
                    <Select
                        value={vehiclePlate}
                        label={t('planning.fleet.fields.plate')}
                        onChange={(event) => setVehiclePlate(event.target.value)}
                    >
                        {trucks.map((truck) => (
                            <MenuItem key={truck.id} value={truck.plate}>
                                {truck.plate}
                            </MenuItem>
                        ))}
                    </Select>
                </FormControl>
            </DialogContent>
            <DialogActions>
                <Button variant="outlined" onClick={onClose}>
                    {t('common.cancel')}
                </Button>
                <Button variant="contained" onClick={handleConfirm}>
                    {t('planning.orders.integration.confirmAndSend')}
                </Button>
            </DialogActions>
        </Dialog>
    );
}
