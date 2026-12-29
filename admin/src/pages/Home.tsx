import { useQuery } from '@tanstack/react-query';
import { Link } from 'react-router';
import { api } from '../api';
import banner from '../assets/banner.jpg';
import classesImage from '../assets/tile_classes.png';
import peopleImage from '../assets/tile_people.png';
import scheduleImage from '../assets/tile_schedule.png';
import { Icon } from '../components/Icon';
import { Loaded, PageHeader, SectionTitle } from '../components/ui';
import { dayNames, list, longDate, timeRange } from '../format';
import { plural, t } from '../settings';

export function Home() {
  const dashboard = useQuery({ queryKey: ['dashboard'], queryFn: api.dashboard });
  const lessons = useQuery({ queryKey: ['lessons'], queryFn: api.lessons });
  const today = new Date();

  return (
    <>
      <PageHeader
        title={t('Home')}
        text={longDate(today)}
      >
        <Link to="/news/new" className="button outline"><Icon name="news" size={18} />{t('Post news')}</Link>
        <Link to="/people?add" className="button"><Icon name="add" size={18} />{t('Add person')}</Link>
      </PageHeader>
      <Loaded queries={[dashboard, lessons]}>
        {() => {
          const school = dashboard.data!;
          const requests = school.deletionRequests;
          const people = school.students + school.teachers + school.parents + school.admins;
          const days = [...new Set(lessons.data!.map((lesson) => lesson.day))].sort();
          const todaysLessons = lessons.data!.filter((lesson) => lesson.day === today.getDay());
          const { studentsWithoutClass, parentsWithoutChildren, groupsWithoutTeacher } = school;
          const names = studentsWithoutClass.map((student) => student.fullName);
          const isAllSet = studentsWithoutClass.length + parentsWithoutChildren.length + groupsWithoutTeacher.length === 0;

          return (
            <>
              <section className="banner">
                <img src={banner} alt="" />
                <div>
                  <h2>
                    {/* The words between the stars are green. */}
                    {(requests === 0
                      ? t('No *account requests* to answer')
                      : plural(requests, '{count} *account request* to answer', '{count} *account requests* to answer')
                    ).split('*').map((part, index) => (index === 1 ? <span key={index} className="green-text">{part}</span> : part))}
                  </h2>
                  <p className="subtitle">
                    {requests === 0
                      ? t('When someone asks to delete their account, you answer it here.')
                      : plural(requests, 'One person asked to delete their account.', '{count} people asked to delete their account.')}
                  </p>
                  {requests > 0 && <Link to="/requests" className="button">{t('Check now')}</Link>}
                </div>
              </section>

              <div className="tiles">
                <Link to="/people" className="tile blue">
                  <img src={peopleImage} alt="" />
                  <strong>{plural(people, '{count} person', '{count} people')}</strong>
                  <span>
                    {[
                      plural(school.students, '{count} student', '{count} students'),
                      plural(school.teachers, '{count} teacher', '{count} teachers'),
                      plural(school.parents, '{count} parent', '{count} parents'),
                      plural(school.admins, '{count} admin', '{count} admins'),
                    ].join(', ')}
                  </span>
                </Link>
                <Link to="/classes" className="tile purple">
                  <img src={classesImage} alt="" />
                  <strong>{plural(school.classes, '{count} class', '{count} classes')}</strong>
                  <span>
                    {t('{subjects} taught by {teachers}', {
                      subjects: plural(school.subjects, '{count} subject', '{count} subjects'),
                      teachers: plural(school.teachers, '{count} teacher', '{count} teachers'),
                    })}
                  </span>
                </Link>
                <Link to="/schedule" className="tile green">
                  <img src={scheduleImage} alt="" />
                  <strong>{plural(school.lessons, '{count} lesson a week', '{count} lessons a week')}</strong>
                  <span>
                    {days.length === 0
                      ? t('Add the first lesson')
                      : days.length === 1
                        ? t(dayNames[days[0]])
                        : t('{first} to {last}', { first: t(dayNames[days[0]]), last: t(dayNames[days.at(-1)!]) })}
                  </span>
                </Link>
              </div>

              <div className="columns">
                <section className="card tinted">
                  <SectionTitle title={t("Today's lessons")}>
                    <Link to="/schedule" className="link">{t('See the week')}</Link>
                  </SectionTitle>
                  {todaysLessons.length === 0 && <p className="text">{t('There are no lessons today.')}</p>}
                  <div>
                    {todaysLessons.map((lesson) => (
                      <div key={lesson.id} className="lesson-row">
                        <span className="when">{timeRange(lesson)}</span>
                        <span className="stack-2">
                          <span className="name">{lesson.subjectName}, {lesson.className}</span>
                          <span className="small">{lesson.teacherName}</span>
                        </span>
                      </div>
                    ))}
                  </div>
                </section>

                <section className="card">
                  <SectionTitle title={t('Needs your attention')} />
                  {isAllSet && <p className="text">{t('Everything is set up.')}</p>}
                  <div>
                    {studentsWithoutClass.length > 0 && (
                      <Attention
                        title={plural(names.length, '{count} student has no class', '{count} students have no class')}
                        text={names.length > 3
                          ? t('{names} and {count} more', { names: names.slice(0, 2).join(', '), count: names.length - 2 })
                          : list(names)}
                        to="/classes"
                        action={t('Add to a class')}
                      />
                    )}
                    {groupsWithoutTeacher.map((group) => (
                      <Attention
                        key={group.allocationId}
                        title={t('{class} has no {subject} teacher', { class: group.className, subject: group.subjectName })}
                        text={t('Its students have no {subject} lessons', { subject: group.subjectName })}
                        to={`/classes/${group.classId}`}
                        action={t('Choose a teacher')}
                      />
                    ))}
                    {parentsWithoutChildren.length > 0 && (
                      <Attention
                        title={plural(
                          parentsWithoutChildren.length, '{count} parent has no child linked', '{count} parents have no child linked',
                        )}
                        text={t('They see an empty app until you link one')}
                        to={parentsWithoutChildren.length === 1 ? `/people/${parentsWithoutChildren[0].id}` : '/people?role=Parent'}
                        action={t('Link children')}
                      />
                    )}
                  </div>
                </section>
              </div>
            </>
          );
        }}
      </Loaded>
    </>
  );
}

function Attention({ title, text, to, action }: { title: string; text: string; to: string; action: string }) {
  return (
    <div className="attention">
      <span className="stack-2">
        <span className="name">{title}</span>
        <span className="small">{text}</span>
      </span>
      <Link to={to} className="link">{action}</Link>
    </div>
  );
}
