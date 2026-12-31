import type { Metadata } from 'next';
import Link from 'next/link';
import LegalPage, { CONTACT_EMAIL } from '@/components/marketing/LegalPage';

export const metadata: Metadata = { title: 'Terms - SpendBear' };

export default function TermsPage() {
  return (
    <LegalPage
      title="Terms"
      updated="December 31, 2026"
      intro="SpendBear is a free tool for keeping track of your own spending. By using it you agree to the following."
      sections={[
        {
          title: 'Your account',
          paragraphs: ['Use your own email address and keep your login to yourself. You can delete your account at any time under Settings.'],
        },
        {
          title: 'Your data',
          paragraphs: [
            'What you enter stays yours. Only import statements that you are allowed to share.',
            <>What is stored, and who handles it, is on the <Link href="/privacy" className="font-medium text-accent hover:underline">privacy page</Link>.</>,
          ],
        },
        {
          title: 'Check the numbers',
          paragraphs: [
            'Statements are read by AI, which makes mistakes. Compare imported transactions with your statement before you rely on them.',
            'SpendBear is not financial, tax or legal advice.',
          ],
        },
        {
          title: 'Fair use',
          paragraphs: ['Don’t try to get into other people’s accounts, overload the service or use it for anything illegal. Accounts that do can be closed.'],
        },
        {
          title: 'No guarantee',
          paragraphs: ['SpendBear is provided as it is. It can be unavailable, contain errors or lose data, so keep your own records. As far as the law allows, there is no liability for damage from using it.'],
        },
        {
          title: 'Changes',
          paragraphs: ['SpendBear and these terms can change. The date at the top says when the terms last did.'],
        },
        {
          title: 'Questions',
          paragraphs: [`Write to ${CONTACT_EMAIL}.`],
        },
      ]}
    />
  );
}
