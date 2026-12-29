import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { api, type Person, type Role } from '../api';
import { TextField, useDelayed } from './ui';
import { t } from '../settings';

/** Searches for people and lets the admin select one, or several with `isMultiple`. */
export function PersonPicker({ label, role, exclude, selected, onChange, isMultiple, showAll }: {
  label: string;
  role: Role;
  /** IDs of people who cannot be selected, for example because they are linked already. */
  exclude: string[];
  selected: Person[];
  onChange: (people: Person[]) => void;
  isMultiple?: boolean;
  /** Whether people are listed before the admin types a name. */
  showAll?: boolean;
}) {
  const [text, setText] = useState('');
  const search = useDelayed(text.trim());
  const isSearching = showAll || search !== '';
  const { data, error } = useQuery({
    queryKey: ['people', 'picker', role, search],
    queryFn: () => api.people({ role, search, pageSize: 50 }),
    enabled: isSearching,
    placeholderData: keepPreviousData,
  });
  const found = isSearching ? (data?.items ?? []).filter((person) => !exclude.includes(person.id)) : [];
  // Selected people stay in the list when the search no longer finds them.
  const people = [...selected, ...found.filter((person) => !selected.some((s) => s.id === person.id))];

  return (
    <div className="picker">
      <TextField
        label={label}
        icon="search"
        type="search"
        placeholder={t('Search by name or username')}
        autoComplete="off"
        value={text}
        onChange={(event) => setText(event.target.value)}
        // Enter only searches: it must not send the form around it.
        onKeyDown={(event) => event.key === 'Enter' && event.preventDefault()}
      />
      {error && <p className="error" role="alert">{error.message}</p>}
      {people.length > 0 && (
        <ul>
          {people.map((person) => {
            const isSelected = selected.some((s) => s.id === person.id);
            return (
              <li key={person.id}>
                <label>
                  <input
                    type="checkbox"
                    checked={isSelected}
                    onChange={() =>
                      onChange(
                        isSelected
                          ? selected.filter((s) => s.id !== person.id)
                          : isMultiple ? [...selected, person] : [person],
                      )
                    }
                  />
                  <span className="stack-2">
                    <span className="name">{person.fullName}</span>
                    <span className="small">{person.username}</span>
                  </span>
                </label>
              </li>
            );
          })}
        </ul>
      )}
      {isSearching && data && found.length === 0 && (
        <p className="small" role="status">
          {search ? t('Nobody new found for “{search}”.', { search }) : t('There is nobody to add.')}
        </p>
      )}
      {isSearching && data && data.totalCount > data.items.length && (
        <p className="small">{t('Only the first {count} are shown. Search to find the others.', { count: data.items.length })}</p>
      )}
    </div>
  );
}
