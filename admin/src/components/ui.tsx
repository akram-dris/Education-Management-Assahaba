import { useQueryClient, useMutation, useQuery, type UseQueryResult } from '@tanstack/react-query';
import { useEffect, useId, useRef, useState, type ComponentProps, type FormEvent, type ReactNode } from 'react';
import { Link } from 'react-router';
import { api } from '../api';
import { initials, subjectColor } from '../format';
import { Icon, type IconName } from './Icon';
import { t } from '../settings';

/** Sends a change, then loads everything on the page again. */
export function useChange<T = void, R = unknown>(change: (input: T) => Promise<R>, onDone?: (result: R) => void) {
  const queries = useQueryClient();
  // Uploaded files never change.
  const reload = () => queries.invalidateQueries({ predicate: (query) => query.queryKey[0] !== 'file' });
  return useMutation({
    mutationFn: change,
    onSuccess: async (result) => {
      onDone?.(result);
      await reload();
    },
    // Part of a change can be saved before the rest fails.
    onError: reload,
  });
}

export function usePageTitle(title: string, site = t('School administration')) {
  const full = `${title} | ${site}`;
  useEffect(() => {
    document.title = full;
  }, [full]);
}

export function PageHeader(props: {
  title: string;
  text?: ReactNode;
  back?: { to: string; label: string };
  children?: ReactNode;
}) {
  usePageTitle(props.title);
  return (
    <header className="page-header">
      <div className="stack-6">
        {props.back && (
          <Link className="back" to={props.back.to}>
            <Icon name="back" size={16} />
            {props.back.label}
          </Link>
        )}
        <h1>{props.title}</h1>
        {props.text && <p className="subtitle">{props.text}</p>}
      </div>
      {props.children && <div className="row">{props.children}</div>}
    </header>
  );
}

export function SectionTitle({ title, children }: { title: string; children?: ReactNode }) {
  return (
    <div className="section-title">
      <h2>{title}</h2>
      {children}
    </div>
  );
}

/** Shows the content when every query is ready. */
export function Loaded({ queries, children }: { queries: UseQueryResult<unknown>[]; children: () => ReactNode }) {
  const failed = queries.find((query) => query.isError && query.data === undefined);
  if (failed) {
    return (
      <div className="card" role="alert">
        <p>{failed.error?.message}</p>
        <div>
          <button className="button outline" onClick={() => queries.forEach((q) => q.isError && void q.refetch())}>
            {t('Try again')}
          </button>
        </div>
      </div>
    );
  }
  if (queries.some((query) => query.data === undefined)) return <p className="subtitle" role="status">{t('Loading…')}</p>;
  return children();
}

export function ErrorText({ error }: { error: Error | null }) {
  return error && <p className="error" role="alert">{error.message}</p>;
}

export function Avatar({ name, size = 40 }: { name: string; size?: number }) {
  return (
    <span aria-hidden="true" className="avatar" style={{ width: size, height: size, fontSize: size * 0.36 }}>
      {initials(name)}
    </span>
  );
}

export function PersonCell({ person, showUsername, to, size }: {
  person: { fullName: string; username: string };
  showUsername?: boolean;
  to?: string;
  size?: number;
}) {
  const cell = (
    <span className="person">
      <Avatar name={person.fullName} size={size} />
      <span className="stack-2">
        <span className="name">{person.fullName}</span>
        {showUsername && <span className="small">{person.username}</span>}
      </span>
    </span>
  );
  return to ? <Link to={to} className="plain">{cell}</Link> : cell;
}

export const Tag = ({ color, children }: { color: string; children: ReactNode }) => (
  <span className={`tag ${color}`}>{children}</span>
);
export const SubjectTag = ({ name }: { name: string }) => <Tag color={subjectColor(name)}>{name}</Tag>;

export function IconButton({ icon, label, green, ...props }: ComponentProps<'button'> & {
  icon: IconName;
  label: string;
  green?: boolean;
}) {
  return (
    <button type="button" aria-label={label} title={label} className={`icon-button${green ? ' green' : ''}`} {...props}>
      <Icon name={icon} />
    </button>
  );
}

/** Filters of which one is active. */
export function Chips<T extends string>({ label, options, value, onChange }: {
  label: string;
  options: { value: T; label: string }[];
  value: T;
  onChange: (value: T) => void;
}) {
  return (
    <div className="chips" role="group" aria-label={label}>
      {options.map((option) => (
        <button
          key={option.value}
          type="button"
          className="chip"
          aria-pressed={option.value === value}
          onClick={() => onChange(option.value)}
        >
          {option.value === value && <Icon name="check" size={16} />}
          {option.label}
        </button>
      ))}
    </div>
  );
}

function FieldFrame({ id, label, hint, icon, end, children }: {
  id: string;
  label: string;
  hint?: string;
  icon?: IconName;
  end?: ReactNode;
  children: ReactNode;
}) {
  return (
    <div className="field">
      <label htmlFor={id}>{label}</label>
      <div className={`control${icon ? ' with-icon' : ''}${end ? ' with-end' : ''}`}>
        {icon && <span className="start"><Icon name={icon} /></span>}
        {children}
        {end}
      </div>
      {hint && <span className="small" id={`${id}-hint`}>{hint}</span>}
    </div>
  );
}

type FieldProps = { label: string; hint?: string; icon?: IconName };

export function TextField({ label, hint, icon, type, ...props }: FieldProps & ComponentProps<'input'>) {
  const id = useId();
  const [isVisible, setIsVisible] = useState(false);
  const isPassword = type === 'password';
  return (
    <FieldFrame
      id={id}
      label={label}
      hint={hint}
      icon={icon}
      end={isPassword && (
        <button
          type="button"
          className="end"
          aria-label={isVisible ? t('Hide password') : t('Show password')}
          aria-pressed={isVisible}
          onClick={() => setIsVisible(!isVisible)}
        >
          <Icon name="eye" size={18} />
        </button>
      )}
    >
      <input
        id={id}
        type={isPassword && isVisible ? 'text' : type}
        aria-describedby={hint && `${id}-hint`}
        {...props}
      />
    </FieldFrame>
  );
}

export function SelectField({ label, hint, children, ...props }: FieldProps & ComponentProps<'select'>) {
  const id = useId();
  return (
    <FieldFrame id={id} label={label} hint={hint} end={<span className="end"><Icon name="down" size={18} /></span>}>
      <select id={id} aria-describedby={hint && `${id}-hint`} {...props}>{children}</select>
    </FieldFrame>
  );
}

export function TextArea({ label, ...props }: FieldProps & ComponentProps<'textarea'>) {
  const id = useId();
  return (
    <div className="field">
      <label htmlFor={id}>{label}</label>
      <textarea id={id} {...props} />
    </div>
  );
}

export function Dialog({ title, text, width = 560, onClose, children }: {
  title: string;
  text?: ReactNode;
  width?: number;
  onClose: () => void;
  children: ReactNode;
}) {
  const ref = useRef<HTMLDialogElement>(null);
  const id = useId();
  useEffect(() => {
    const dialog = ref.current!;
    if (!dialog.open) dialog.showModal();
    return () => dialog.close();
  }, []);
  return (
    <dialog
      ref={ref}
      aria-labelledby={id}
      style={{ maxWidth: width }}
      onCancel={(event) => {
        event.preventDefault();
        onClose();
      }}
    >
      <div className="dialog-header">
        <div className="stack-6">
          <h2 id={id}>{title}</h2>
          {text && <p className="text">{text}</p>}
        </div>
        <IconButton icon="close" label={t('Close')} onClick={onClose} />
      </div>
      {children}
    </dialog>
  );
}

/** A dialog with a form, a cancel button and one main action. */
export function FormDialog({ action, isBusy, error, onSubmit, canSubmit = true, extra, children, ...dialog }: Omit<
  ComponentProps<typeof Dialog>, 'children'
> & {
  action: string;
  isBusy: boolean;
  error: Error | null;
  onSubmit: () => void;
  canSubmit?: boolean;
  extra?: ReactNode;
  children: ReactNode;
}) {
  return (
    <Dialog {...dialog}>
      <form className="dialog-form" onSubmit={submit(onSubmit)}>
        {children}
        <ErrorText error={error} />
        <div className="actions">
          {extra}
          <button type="button" className="button grey" onClick={dialog.onClose}>{t('Cancel')}</button>
          <button className="button" disabled={isBusy || !canSubmit}>{action}</button>
        </div>
      </form>
    </Dialog>
  );
}

export const submit = (action: () => void) => (event: FormEvent) => {
  event.preventDefault();
  action();
};

/** Asks before something is deleted or removed. */
export function ConfirmDialog({ title, text, keep = t('Cancel'), action, onConfirm, onClose, onDone }: {
  title: string;
  text: string;
  keep?: string;
  action: string;
  onConfirm: () => Promise<unknown>;
  onClose: () => void;
  /** Replaces `onClose` after it succeeded, for example to leave the page. */
  onDone?: () => void;
}) {
  const change = useChange<void>(onConfirm, onDone ?? onClose);
  return (
    <Dialog title={title} text={text} width={480} onClose={onClose}>
      <ErrorText error={change.error} />
      <div className="actions">
        <button type="button" className="button grey" onClick={onClose}>{keep}</button>
        <button type="button" className="button danger" disabled={change.isPending} onClick={() => change.mutate()}>
          <Icon name="trash" size={18} />
          {action}
        </button>
      </div>
    </Dialog>
  );
}

/** An image from the backend. Nothing is shown while it loads or when it cannot be opened. */
export function FileImage({ id, ...props }: { id: string } & ComponentProps<'img'>) {
  const { data } = useQuery({ queryKey: ['file', id], queryFn: () => api.file(id), staleTime: Infinity });
  const [url, setUrl] = useState<string>();
  useEffect(() => {
    if (!data) return;
    const created = URL.createObjectURL(data);
    setUrl(created);
    return () => URL.revokeObjectURL(created);
  }, [data]);
  return url ? <img src={url} {...props} /> : <span className={`${props.className ?? ''} image-loading`} />;
}

/** The value, a moment after the user stopped typing. */
export function useDelayed<T>(value: T, delay = 300): T {
  const [delayed, setDelayed] = useState(value);
  useEffect(() => {
    const timer = setTimeout(() => setDelayed(value), delay);
    return () => clearTimeout(timer);
  }, [value, delay]);
  return delayed;
}
