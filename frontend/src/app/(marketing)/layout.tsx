export default function MarketingLayout({
  children,
}: {
  children: React.ReactNode;
}) {
  return (
    <div data-density="editorial" className="min-h-screen">
      {children}
    </div>
  );
}
