import type { Metadata } from "next";
import { Auth0Provider } from "@auth0/nextjs-auth0/client";
import { Toaster } from "sonner";
import MotionProvider from "@/lib/providers/MotionProvider";
import QueryProvider from "@/lib/providers/QueryProvider";
import { THEME_SCRIPT } from "@/lib/theme";
import { icons, mono, sans } from "./fonts";
import "./globals.css";

export const metadata: Metadata = {
  title: "SpendBear - Know where your money went",
  description: "A free expense tracker. Log what you spend or import a PDF statement, set budgets, and see each month broken down by category.",
};

export default function RootLayout({
  children,
}: {
  children: React.ReactNode;
}) {
  return (
    <html lang="en" suppressHydrationWarning className={`${sans.variable} ${mono.variable} ${icons.variable}`}>
      <head>
        {/* Before anything is drawn, so a chosen theme doesn't flash */}
        <script dangerouslySetInnerHTML={{ __html: THEME_SCRIPT }} />
      </head>
      <body className="font-sans antialiased">
        <Auth0Provider>
          <QueryProvider>
            <MotionProvider>{children}</MotionProvider>
          </QueryProvider>
          <Toaster
            theme="system"
            position="bottom-right"
            toastOptions={{
              style: {
                background: 'var(--surface)',
                color: 'var(--ink)',
                borderColor: 'var(--line)',
                borderRadius: '6px',
                boxShadow: 'none',
                fontFamily: 'inherit',
              },
            }}
          />
        </Auth0Provider>
      </body>
    </html>
  );
}
