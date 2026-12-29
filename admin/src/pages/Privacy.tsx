import { PublicPage } from '../components/PublicPage';
import { t } from '../settings';

/** The same text as privacy_policy_screen.dart of the app. The school approved it. */
export function Privacy() {
  const parts = [
    [t('What the school keeps'), t('Your name, username and password. The password is stored so that nobody can read it.\nFor your child: name, username, password, class, attendance, homework with its files, grades and teachers’ remarks.\nAn email, a phone number, an address and a photo, only if they are added.\nYour agreements, with their date.')],
    [t('Why the school keeps it'), t('To teach your child, follow their progress and keep you informed. It is not used for anything else.')],
    [t('Who can see your child’s information'), t('You, your child, their teachers and the school’s admins. Other parents and other students cannot see it.')],
    [t('How long it is kept'), t('Everything about your child is deleted 30 days after your child leaves the school. Safety copies are deleted 14 days later. Your agreement is kept without the name of your child.')],
    [t('What you can do'), t('You can read and withdraw your agreement in your profile at any time. You can also ask the school to show, correct or delete what it keeps about your child.')],
    [t('Questions'), t('Ask the school. It answers for this information.')],
  ];
  return (
    <PublicPage title={t('Privacy policy')} link={{ to: '/delete-account', label: t('Delete your account') }}>
      {parts.map(([title, text]) => (
        <section key={title} className="stack-6">
          <h2>{title}</h2>
          {text.split('\n').map((line) => <p key={line}>{line}</p>)}
        </section>
      ))}
    </PublicPage>
  );
}
