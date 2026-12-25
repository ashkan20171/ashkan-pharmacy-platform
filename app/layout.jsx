import './globals.css';

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL || 'https://example.com';
export const metadata = {
  metadataBase: new URL(siteUrl),
  title: { default: 'Ashkan Pharmacy | داروخانه آنلاین اشکان', template: '%s | Ashkan Pharmacy' },
  description: 'خرید آنلاین محصولات سلامت، تجهیزات پزشکی و محصولات بهداشتی از داروخانه اشکان. مشاهده محصولات و ارسال درخواست بررسی نسخه توسط داروساز.',
  applicationName: 'Ashkan Pharmacy',
  keywords: ['داروخانه آنلاین', 'خرید محصولات سلامت', 'تجهیزات پزشکی', 'مکمل غذایی', 'اشکان'],
  alternates: { canonical: '/' },
  openGraph: { type: 'website', locale: 'fa_IR', siteName: 'Ashkan Pharmacy', title: 'داروخانه آنلاین اشکان', description: 'همراه مطمئن شما برای مراقبت از سلامتی', url: '/' },
  robots: { index: true, follow: true, googleBot: { index: true, follow: true, 'max-image-preview': 'large', 'max-snippet': -1, 'max-video-preview': -1 } },
};

export default function RootLayout({ children }) {
  const structuredData = { '@context': 'https://schema.org', '@type': 'Pharmacy', name: 'Ashkan Pharmacy', description: 'داروخانه آنلاین اشکان؛ محصولات سلامت و تجهیزات پزشکی', url: siteUrl, inLanguage: 'fa-IR' };
  return <html lang="fa" dir="rtl"><body>{children}<script type="application/ld+json" dangerouslySetInnerHTML={{ __html: JSON.stringify(structuredData) }} /></body></html>;
}
