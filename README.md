Planners Confirm & Send a TO to the FT so the assigned plate can execute it.

Open the modal, pick a plate, submit. The backend assigns the plate (RFF / Unplanned → Planned while the TO is still CH), stamps xmin, and enqueues TransportOrderSent after SaveChangesAsync succeeds.

An ATA job from the FMS also writes the same TO (InProgress / POD). Send must fail when the TO is already CAN / POD / FIN, or when plate or first-stop ETA is missing.

Two planners — or a planner and the ATA job — can write the same row at once. xmin is the concurrency token.

Send is a TMS handoff, not an AH.
