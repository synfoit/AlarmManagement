// src/components/ConfirmDialog.tsx
import React from 'react';
import { BiSolidTrash, BiX } from 'react-icons/bi';

interface ConfirmDialogProps {
  open: boolean; // Controls modal visibility
  title: string; // Modal heading
  message: React.ReactNode; // Modal description (can contain JSX)
  confirmText?: string; // Confirm button label
  cancelText?: string; // Cancel button label
  loading?: boolean; // Disables buttons while the API call is running
  onConfirm: () => void; // Called when user clicks the confirm button
  onCancel: () => void; // Called on cancel / backdrop click / ESC
}

export default function ConfirmDialog({
  open,
  title,
  message,
  confirmText = 'Delete',
  cancelText = 'Cancel',
  loading = false,
  onConfirm,
  onCancel,
}: ConfirmDialogProps) {
  // Close the modal when the ESC key is pressed
  React.useEffect(() => {
    if (!open) return;
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape' && !loading) onCancel();
    };
    document.addEventListener('keydown', onKey);
    return () => document.removeEventListener('keydown', onKey);
  }, [open, loading, onCancel]);

  if (!open) return null;

  return (
    // Backdrop – clicking outside the card closes the modal
    <div
      className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 px-4"
      onClick={() => !loading && onCancel()}
      role="dialog"
      aria-modal="true"
    >
      {/* Modal card – stop click bubbling so inside clicks don't close it */}
      <div
        className="relative w-full max-w-sm rounded-xl bg-white p-6 text-center shadow-xl"
        onClick={(e) => e.stopPropagation()}
      >
        {/* Close (X) icon */}
        <button
          type="button"
          onClick={onCancel}
          disabled={loading}
          className="absolute right-3 top-3 text-gray-400 hover:text-gray-600 disabled:opacity-50"
          aria-label="Close"
        >
          <BiX className="text-2xl" />
        </button>

        {/* Red circle with trash icon */}
        <div className="mx-auto mb-4 flex h-14 w-14 items-center justify-center rounded-full bg-red-100">
          <BiSolidTrash className="text-2xl text-red-500" />
        </div>

        <h3 className="mb-2 text-base font-semibold text-gray-800">{title}</h3>
        <p className="mb-6 text-sm text-gray-500">{message}</p>

        {/* Action buttons */}
        <div className="flex justify-center gap-3">
          <button
            type="button"
            onClick={onConfirm}
            disabled={loading}
            className="rounded bg-red-500 px-5 py-2 text-sm font-medium text-white hover:bg-red-600 focus:outline-none disabled:opacity-60"
          >
            {loading ? 'Deleting...' : confirmText}
          </button>
          <button
            type="button"
            onClick={onCancel}
            disabled={loading}
            className="rounded bg-gray-500 px-5 py-2 text-sm font-medium text-white hover:bg-gray-600 focus:outline-none disabled:opacity-50"
          >
            {cancelText}
          </button>
        </div>
      </div>
    </div>
  );
}
