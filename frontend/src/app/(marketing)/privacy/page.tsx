import type { Metadata } from 'next';
import LegalPage, { CONTACT_EMAIL } from '@/components/marketing/LegalPage';

export const metadata: Metadata = { title: 'Privacy - SpendBear' };

const Name = ({ children }: { children: string }) => <span className="font-medium text-ink">{children}</span>;

// Every line describes what the code does. Change it together with the code
export default function PrivacyPage() {
  return (
    <LegalPage
      title="Privacy"
      updated="December 31, 2026"
      intro="SpendBear keeps what you enter so it can show it back to you. It is not sold and not used for advertising."
      sections={[
        {
          title: 'What is stored',
          list: [
            <><Name>Your account:</Name> your name, your email address and the ID of your login.</>,
            <><Name>Your finances:</Name> the transactions, categories and budgets you add, the totals calculated from them, and your alerts.</>,
            <><Name>Imported statements:</Name> the file name and the transactions found in it. The PDF itself is not kept. Its text is deleted once it has been read. If reading fails, the text is kept for about a day so you can try again.</>,
            <><Name>Error reports:</Name> when something breaks, the page, the error message and technical details. Not what you typed.</>,
          ],
        },
        {
          title: 'Who else handles it',
          paragraphs: ['These companies run parts of SpendBear and get only what their part needs.'],
          list: [
            <><Name>Auth0</Name> handles signing in. It holds your email address and, if you use one, your password. SpendBear never sees the password.</>,
            <><Name>Neon</Name> hosts the database.</>,
            <><Name>Microsoft Azure</Name> runs the server and collects error reports.</>,
            <><Name>Vercel</Name> delivers the website.</>,
            <><Name>OpenAI</Name> gets the text of a statement when you import one, along with your category names, to pick out the transactions. If you add transactions by hand, nothing is sent there.</>,
          ],
        },
        {
          title: 'Cookies',
          paragraphs: ['SpendBear uses cookies only to sign you in and keep you signed in. Your choice of theme is stored in your browser. There are no advertising or tracking cookies.'],
        },
        {
          title: 'Your choices',
          paragraphs: [
            'Under Settings you can correct your name, download everything stored about you, and delete your account.',
            'Deleting removes your data and your login right away. Copies can remain in the database’s backup history for a limited time, until they expire.',
          ],
        },
        {
          title: 'Questions',
          paragraphs: [`Write to ${CONTACT_EMAIL}.`],
        },
      ]}
    />
  );
}
