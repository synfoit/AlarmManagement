// src/features/ui/Toast.tsx
import React from 'react';
import {
  BiSolidCheckCircle,
  BiSolidErrorCircle,
  BiSolidError,
  BiSolidInfoCircle,
  BiX,
} from 'react-icons/bi';

export type ToastType = 'success' | 'error' | 'warning' | 'info';

export interface ToastItem {
  id: number;
  type: ToastType;
  message: string;
}

// Auto-close time in ms (also controls the progress bar speed)
const TOAST_DURATION = 4000;
// Duration of the exit animation in ms
const EXIT_DURATION = 200;
// Maximum number of toasts visible at the same time
const MAX_TOASTS = 4;

// ---------- Hook: manages the list of toasts ----------
export function useToast() {
  const [toasts, setToasts] = React.useState<ToastItem[]>([]);

  // Show a new toast (keeps only the latest MAX_TOASTS)
  const showToast = React.useCallback((type: ToastType, message: string) => {
    const id = Date.now() + Math.random();
    setToasts((prev) => [...prev, { id, type, message }].slice(-MAX_TOASTS));
  }, []);

  // Remove a toast by id
  const removeToast = React.useCallback((id: number) => {
    setToasts((prev) => prev.filter((t) => t.id !== id));
  }, []);

  return { toasts, showToast, removeToast };
}

// ---------- Visual config per toast type ----------
// Full class names are used so Tailwind can detect them at build time
const config: Record<
  ToastType,
  {
    title: string;
    icon: React.ReactNode;
    accent: string; // left border color
    iconBg: string; // icon circle background
    bar: string; // progress bar color
    showBar: boolean; // false => no progress bar (closes with a plain timer)
  }
> = {
  success: {
    title: 'Success',
    icon: <BiSolidCheckCircle className="text-2xl text-green-600" />,
    accent: 'border-l-green-500',
    iconBg: 'bg-green-100',
    bar: 'bg-green-500',
    showBar: true,
  },
  error: {
    title: 'Error',
    icon: <BiSolidErrorCircle className="text-2xl text-red-600" />,
    accent: 'border-l-red-500',
    iconBg: 'bg-red-100',
    bar: 'bg-red-500',
    showBar: true,
  },
  warning: {
    title: 'Warning',
    icon: <BiSolidError className="text-2xl text-amber-600" />,
    accent: 'border-l-amber-500',
    iconBg: 'bg-amber-100',
    bar: 'bg-amber-500',
    showBar: false, // warning has no progress bar
  },
  info: {
    title: 'Info',
    icon: <BiSolidInfoCircle className="text-2xl text-sky-600" />,
    accent: 'border-l-sky-600',
    iconBg: 'bg-sky-100',
    bar: 'bg-sky-600',
    showBar: true,
  },
};

// ---------- Single toast card ----------
function ToastCard({
  toast,
  onClose,
}: {
  toast: ToastItem;
  onClose: (id: number) => void;
}) {
  const [leaving, setLeaving] = React.useState(false);
  const closeTimer = React.useRef<ReturnType<typeof setTimeout> | null>(null);
  const autoTimer = React.useRef<ReturnType<typeof setTimeout> | null>(null);
  const { title, icon, accent, iconBg, bar, showBar } = config[toast.type];

  // Always call the latest onClose without re-creating the handlers below,
  // so a parent re-render can never reset the auto-close timer
  const onCloseRef = React.useRef(onClose);
  React.useEffect(() => {
    onCloseRef.current = onClose;
  }, [onClose]);

  // Play the exit animation first, then remove the toast from the list
  const handleClose = React.useCallback(() => {
    if (closeTimer.current) return; // already closing
    if (autoTimer.current) {
      clearTimeout(autoTimer.current);
      autoTimer.current = null;
    }
    setLeaving(true);
    closeTimer.current = setTimeout(
      () => onCloseRef.current(toast.id),
      EXIT_DURATION
    );
  }, [toast.id]);

  // Timer based auto close - used only when there is no progress bar
  // (the progress bar closes the toast by itself when its animation ends)
  const startAutoClose = React.useCallback(() => {
    if (showBar) return;
    if (autoTimer.current) clearTimeout(autoTimer.current);
    autoTimer.current = setTimeout(handleClose, TOAST_DURATION);
  }, [showBar, handleClose]);

  const pauseAutoClose = React.useCallback(() => {
    if (showBar) return;
    if (autoTimer.current) {
      clearTimeout(autoTimer.current);
      autoTimer.current = null;
    }
  }, [showBar]);

  React.useEffect(() => {
    startAutoClose();
    return () => {
      if (autoTimer.current) clearTimeout(autoTimer.current);
    };
  }, [startAutoClose]);

  // Clear the pending timer if the component unmounts
  React.useEffect(() => {
    return () => {
      if (closeTimer.current) clearTimeout(closeTimer.current);
    };
  }, []);

  return (
    <div
      // Errors and warnings are announced immediately by screen readers
      role={
        toast.type === 'error' || toast.type === 'warning' ? 'alert' : 'status'
      }
      // Hover pauses the auto close (same as the progress bar behaviour)
      onMouseEnter={pauseAutoClose}
      onMouseLeave={startAutoClose}
      className={`toast-card pointer-events-auto relative w-full overflow-hidden rounded-lg border border-gray-100 border-l-4 bg-white shadow-xl ring-1 ring-black/5 ${accent} ${
        leaving ? 'toast-leave' : 'toast-enter'
      }`}
    >
      <div className="flex items-start gap-3 px-4 py-3">
        {/* Icon inside a tinted circle */}
        <div
          className={`flex h-10 w-10 shrink-0 items-center justify-center rounded-full ${iconBg}`}
        >
          {icon}
        </div>

        {/* Title + message */}
        <div className="min-w-0 flex-1 pt-0.5">
          <p className="text-sm font-semibold text-gray-800">{title}</p>
          <p className="mt-0.5 break-words text-sm text-gray-500">
            {toast.message}
          </p>
        </div>

        {/* Close button */}
        <button
          type="button"
          onClick={handleClose}
          className="shrink-0 rounded p-1 text-gray-400 transition hover:bg-gray-100 hover:text-gray-600 focus:outline-none"
          aria-label="Close notification"
        >
          <BiX className="text-xl" />
        </button>
      </div>

      {/* Progress bar: shrinks over TOAST_DURATION, then closes the toast.
          It pauses while the mouse is over the card (see CSS below).
          Not shown for warning toasts. */}
      {showBar && (
        <div className="h-1 w-full bg-gray-100">
          <div
            className={`toast-progress h-full ${bar}`}
            style={{ animationDuration: `${TOAST_DURATION}ms` }}
            onAnimationEnd={handleClose}
          />
        </div>
      )}
    </div>
  );
}

// ---------- Container: fixed at the top-center of the screen ----------
export function ToastContainer({
  toasts,
  onClose,
}: {
  toasts: ToastItem[];
  onClose: (id: number) => void;
}) {
  return (
    <>
      {/* Keyframes and hover-pause rules (no Tailwind config needed) */}
      <style>{`
        @keyframes toast-in {
          from { opacity: 0; transform: translateY(-20px) scale(0.96); }
          to   { opacity: 1; transform: translateY(0) scale(1); }
        }
        @keyframes toast-out {
          from { opacity: 1; transform: translateY(0) scale(1); }
          to   { opacity: 0; transform: translateY(-12px) scale(0.96); }
        }
        @keyframes toast-progress {
          from { width: 100%; }
          to   { width: 0%; }
        }
        .toast-enter { animation: toast-in 250ms cubic-bezier(0.21, 1.02, 0.73, 1) forwards; }
        .toast-leave { animation: toast-out ${EXIT_DURATION}ms ease-in forwards; }
        .toast-progress { animation-name: toast-progress; animation-timing-function: linear; animation-fill-mode: forwards; }
        .toast-card:hover .toast-progress { animation-play-state: paused; }
        @media (prefers-reduced-motion: reduce) {
          .toast-enter, .toast-leave { animation-duration: 1ms; }
        }
      `}</style>

      {/* z-[70] keeps toasts above modals (ConfirmDialog uses z-50).
          pointer-events-none lets clicks pass through the empty area. */}
      <div
        aria-live="polite"
        className="pointer-events-none fixed left-1/2 top-4 z-[70] flex w-full max-w-md -translate-x-1/2 flex-col items-center gap-3 px-4"
      >
        {toasts.map((t) => (
          <ToastCard key={t.id} toast={t} onClose={onClose} />
        ))}
      </div>
    </>
  );
}
