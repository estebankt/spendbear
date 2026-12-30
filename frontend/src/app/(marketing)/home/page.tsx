import AboutSection from '@/components/marketing/AboutSection';
import ClosingCall from '@/components/marketing/ClosingCall';
import FeaturesSection from '@/components/marketing/FeaturesSection';
import Footer from '@/components/marketing/Footer';
import Header from '@/components/marketing/Header';
import Hero from '@/components/marketing/Hero';
import LedgerPreview from '@/components/marketing/LedgerPreview';
import PricingSection from '@/components/marketing/PricingSection';
import PrivacySection from '@/components/marketing/PrivacySection';
import Section from '@/components/marketing/Section';

export default function HomePage() {
  return (
    <>
      <Header />
      <main>
        <Hero />
        <Section
          id="ledger"
          index="01"
          name="Ledger"
          title="Every transaction, and what it adds up to."
          intro="This is the ledger and category breakdown from the app. Switch months, or pick a category to filter."
        >
          <LedgerPreview />
        </Section>
        <Section id="features" index="02" name="Features" title="Three jobs: get it in, set a limit, read the month.">
          <FeaturesSection />
        </Section>
        <Section id="privacy" index="03" name="Privacy" title="What happens to your data.">
          <PrivacySection />
        </Section>
        <Section id="pricing" index="04" name="Pricing" title="Free to use, with no credit card.">
          <PricingSection />
        </Section>
        <Section id="about" index="05" name="About" title="Built by someone who got tired of overpaying for complexity.">
          <AboutSection />
        </Section>
        <ClosingCall />
      </main>
      <Footer />
    </>
  );
}
