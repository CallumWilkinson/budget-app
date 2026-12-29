import { Back } from './Back';

export function WhyPage() {
  return (
    <main>
      <title>Why I built this · Budget Ledger</title>
      <Back />
      <h1>Why I built this</h1>
      <p>
        There are plenty of budgeting apps, and many want you to link your bank
        account. I never felt comfortable giving a company I don’t know a view
        of everything I spend.
      </p>
      <p>
        So I built one that doesn’t ask. You download a file from your bank,
        open it here, and see where your money went. Your transactions never
        leave your computer, there’s no account to make, and after your first
        visit it works with the internet unplugged.
      </p>
      <p>It’s free and open source, so anyone can check how it works.</p>
      <a href="#/private">Check it yourself</a>
    </main>
  );
}
