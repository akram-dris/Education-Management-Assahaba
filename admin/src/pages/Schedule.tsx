import { useQuery } from '@tanstack/react-query';
import { useEffect, useState } from 'react';
import { useSearchParams } from 'react-router';
import { api, type Lesson } from '../api';
import { Icon, type IconName } from '../components/Icon';
import { Chips, ErrorText, FormDialog, Loaded, PageHeader, SelectField, TextField, useChange } from '../components/ui';
import { dayNames, minutes, subjectColor, time, timeRange } from '../format';
import { plural, t } from '../settings';

const hourHeight = 58;

/** Puts lessons that take place at the same time next to each other. */
export function placeLessons(lessons: Lesson[]): { lesson: Lesson; lane: number; lanes: number }[] {
  const placed: { lesson: Lesson; lane: number; lanes: number }[] = [];
  let group: typeof placed = [];
  let groupEnd = 0;
  for (const lesson of [...lessons].sort((a, b) => a.startTime.localeCompare(b.startTime))) {
    if (minutes(lesson.startTime) >= groupEnd) group = [];
    const taken = group.filter((other) => other.lesson.endTime > lesson.startTime).map((other) => other.lane);
    let lane = 0;
    while (taken.includes(lane)) lane++;
    const item = { lesson, lane, lanes: 1 };
    group.push(item);
    placed.push(item);
    groupEnd = Math.max(...group.map((other) => minutes(other.lesson.endTime)));
    const lanes = Math.max(...group.map((other) => other.lane)) + 1;
    group.forEach((other) => (other.lanes = lanes));
  }
  return placed;
}

export function Schedule() {
  const classes = useQuery({ queryKey: ['classes'], queryFn: api.classes });
  const allLessons = useQuery({ queryKey: ['lessons'], queryFn: api.lessons });
  const [params, setParams] = useSearchParams();
  const [isAdding, setIsAdding] = useState(false);
  const [edited, setEdited] = useState<Lesson>();
  const [pointed, setPointed] = useState<{ lesson: Lesson; place: DOMRect }>();
  const schoolClass = classes.data?.find((item) => item.id === params.get('class')) ?? classes.data?.[0];

  return (
    <>
      <PageHeader title={t('Schedule')} text={t('The same lessons repeat every week')}>
        <button className="button" disabled={!schoolClass} onClick={() => setIsAdding(true)}>
          <Icon name="add" size={18} />{t('Add lesson')}
        </button>
      </PageHeader>
      <Loaded queries={[classes, allLessons]}>
        {() => {
          if (!schoolClass) return <p className="subtitle">{t('Add a class first, then you can plan its lessons.')}</p>;
          const lessons = allLessons.data!.filter((lesson) => lesson.classId === schoolClass.id);
          const firstHour = Math.min(8, ...lessons.map((lesson) => Math.floor(minutes(lesson.startTime) / 60)));
          const lastHour = Math.max(17, ...lessons.map((lesson) => Math.ceil(minutes(lesson.endTime) / 60)));
          const hours = Array.from({ length: lastHour - firstHour }, (_, index) => firstHour + index);
          return (
            <>
              <Chips
                label={t('Class')}
                options={classes.data!.map((item) => ({ value: item.id, label: item.name }))}
                value={schoolClass.id}
                onChange={(id) => setParams({ class: id }, { replace: true })}
              />
              <div className="table">
                <div className="week" style={{ minWidth: 90 + dayNames.length * 130 }}>
                  <div className="hours" aria-hidden="true">
                    <div className="day-name" />
                    {hours.map((hour) => (
                      <div key={hour} className="hour" style={{ height: hourHeight }}>{String(hour).padStart(2, '0')}:00</div>
                    ))}
                  </div>
                  {dayNames.map((name, day) => (
                    <section key={name} className="day" aria-label={t(name)}>
                      <div className={`day-name${day === new Date().getDay() ? ' today' : ''}`}>{t(name)}</div>
                      <div className="day-lessons" style={{ height: hours.length * hourHeight }}>
                        {placeLessons(lessons.filter((lesson) => lesson.day === day)).map(({ lesson, lane, lanes }) => {
                          const start = minutes(lesson.startTime);
                          const height = ((minutes(lesson.endTime) - start) / 60) * hourHeight - 6;
                          return (
                            <button
                              key={lesson.id}
                              className={`lesson ${subjectColor(lesson.subjectName)}${height > 40 ? '' : ' short'}`}
                              style={{
                                top: ((start - firstHour * 60) / 60) * hourHeight + 3,
                                height,
                                left: `calc(${(lane / lanes) * 100}% + 6px)`,
                                width: `calc(${100 / lanes}% - 12px)`,
                              }}
                              aria-label={`${lesson.subjectName}, ${timeRange(lesson)}, ${lesson.teacherName}`}
                              onMouseEnter={(e) => setPointed({ lesson, place: e.currentTarget.getBoundingClientRect() })}
                              onMouseLeave={() => setPointed(undefined)}
                              onFocus={(e) => setPointed({ lesson, place: e.currentTarget.getBoundingClientRect() })}
                              onBlur={() => setPointed(undefined)}
                              onClick={() => {
                                setPointed(undefined);
                                setEdited(lesson);
                              }}
                            >
                              <strong>{lesson.subjectName}</strong>
                              {height > 40 && <span>{timeRange(lesson)}</span>}
                              {height > 60 && <span className="small">{lesson.teacherName}</span>}
                            </button>
                          );
                        })}
                      </div>
                    </section>
                  ))}
                </div>
              </div>
              <p className="text">
                {lessons.length === 0
                  ? t('{class} has no lessons yet.', { class: schoolClass.name })
                  : plural(
                    lessons.length,
                    '{class} has {count} lesson a week. Select it to change or delete it.',
                    '{class} has {count} lessons a week. Select a lesson to change or delete it.',
                    { class: schoolClass.name },
                  )}
              </p>
            </>
          );
        }}
      </Loaded>
      {pointed && !edited && <LessonCard {...pointed} onClose={() => setPointed(undefined)} />}
      {isAdding && <LessonForm classId={schoolClass!.id} onClose={() => setIsAdding(false)} />}
      {edited && <LessonForm lesson={edited} classId={edited.classId} onClose={() => setEdited(undefined)} />}
    </>
  );
}

const cardWidth = 280;
const cardHeight = 230;

/** The details of the lesson under the mouse. Screen readers get them from the label of the lesson. */
function LessonCard({ lesson, place, onClose }: { lesson: Lesson; place: DOMRect; onClose: () => void }) {
  useEffect(() => {
    const onKey = (event: KeyboardEvent) => event.key === 'Escape' && onClose();
    // The card would stay behind while the lesson moves.
    window.addEventListener('scroll', onClose, true);
    window.addEventListener('keydown', onKey);
    return () => {
      window.removeEventListener('scroll', onClose, true);
      window.removeEventListener('keydown', onKey);
    };
  });
  const isRoomRight = place.right + 10 + cardWidth < window.innerWidth;
  const rows: [IconName, string][] = [
    ['calendar', t(dayNames[lesson.day])],
    ['clock', timeRange(lesson)],
    ['person', lesson.teacherName],
    ['people', lesson.className],
  ];
  return (
    <div
      className="lesson-card"
      aria-hidden="true"
      style={{
        width: cardWidth,
        left: isRoomRight ? place.right + 10 : Math.max(8, place.left - cardWidth - 10),
        top: Math.max(8, Math.min(place.top, window.innerHeight - cardHeight)),
      }}
    >
      <strong className={subjectColor(lesson.subjectName)}>{lesson.subjectName}</strong>
      <div>{rows.map(([icon, text]) => <span key={icon}><Icon name={icon} size={18} />{text}</span>)}</div>
    </div>
  );
}

function LessonForm({ lesson, classId: firstClassId, onClose }: { lesson?: Lesson; classId: string; onClose: () => void }) {
  const classes = useQuery({ queryKey: ['classes'], queryFn: api.classes });
  const allGroups = useQuery({ queryKey: ['groups'], queryFn: api.groups });
  const [classId, setClassId] = useState(firstClassId);
  const [allocationId, setAllocationId] = useState(lesson?.allocationId ?? '');
  const [day, setDay] = useState(lesson?.day ?? 0);
  const [start, setStart] = useState(lesson ? time(lesson.startTime) : '');
  const [end, setEnd] = useState(lesson ? time(lesson.endTime) : '');
  const groups = allGroups.data?.filter((group) => group.classId === classId) ?? [];

  const save = useChange(async () => {
    if (end <= start) throw new Error(t('A lesson must end after it starts.'));
    const input = { allocationId, day, startTime: `${start}:00`, endTime: `${end}:00` };
    await (lesson ? api.updateLesson(lesson.id, input) : api.addLesson(input));
  }, onClose);
  const [isSure, setIsSure] = useState(false);
  const remove = useChange(() => api.deleteLesson(lesson!.id), onClose);

  return (
    <FormDialog
      title={lesson ? t('Change lesson') : t('Add lesson')}
      text={t('Students and teachers see it in their schedule.')}
      action={lesson ? t('Save changes') : t('Add lesson')}
      isBusy={save.isPending || remove.isPending}
      error={save.error}
      onSubmit={() => save.mutate()}
      onClose={onClose}
      extra={lesson && (
        <button
          type="button"
          className={`button push ${isSure ? 'danger' : 'danger-outline'}`}
          disabled={remove.isPending}
          onClick={() => (isSure ? remove.mutate() : setIsSure(true))}
        >
          <Icon name="trash" size={18} />
          {isSure ? t('Yes, delete it') : t('Delete lesson')}
        </button>
      )}
    >
      <div className="fields">
        <SelectField
          label={t('Class')} value={classId} disabled={lesson !== undefined}
          onChange={(e) => { setClassId(e.target.value); setAllocationId(''); }}
        >
          {classes.data?.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}
        </SelectField>
        <SelectField
          label={t('Subject and teacher')} required value={allocationId} onChange={(e) => setAllocationId(e.target.value)}
          hint={allGroups.data && groups.length === 0 ? t('This class has no subject yet. Add one on the page of the class.') : undefined}
        >
          <option value="">{t('Choose a subject')}</option>
          {groups.map((group) => <option key={group.id} value={group.id}>{group.subjectName}, {group.teacherName}</option>)}
        </SelectField>
      </div>
      <SelectField label={t('Day')} value={day} onChange={(e) => setDay(Number(e.target.value))}>
        {dayNames.map((name, index) => <option key={name} value={index}>{t(name)}</option>)}
      </SelectField>
      <div className="fields">
        <TextField label={t('Starts')} type="time" required value={start} onChange={(e) => { setStart(e.target.value); save.reset(); }} />
        <TextField label={t('Ends')} type="time" required value={end} onChange={(e) => { setEnd(e.target.value); save.reset(); }} />
      </div>
      <ErrorText error={remove.error ?? allGroups.error} />
    </FormDialog>
  );
}
