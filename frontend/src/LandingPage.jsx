import "./LandingPage.css";

const ArrowIcon = () => (
  <svg viewBox="0 0 24 24" aria-hidden="true">
    <path d="M19 12H5m7 7-7-7 7-7" />
  </svg>
);

const CheckIcon = () => (
  <svg viewBox="0 0 24 24" aria-hidden="true">
    <path d="m5 12 4 4L19 6" />
  </svg>
);

const features = [
  { number: "۰۱", title: "برنامه‌ریزی هوشمند", text: "با توجه به پیش‌نیازها، هم‌نیازها، ظرفیت گروه‌ها و زمان کلاس‌ها، برنامه‌های معتبر پیشنهاد می‌شود." },
  { number: "۰۲", title: "انتخاب با اختیار دانشجو", text: "برنامه‌های پیشنهادی را مقایسه کنید، گروه‌ها را تغییر دهید و نتیجه را مطابق اولویت خودتان تنظیم کنید." },
  { number: "۰۳", title: "مدیریت یکپارچه دانشگاه", text: "ارائه درس‌ها، گروه‌ها، استادان و زمان‌بندی کلاس‌ها در یک پنل مدیریتی قابل کنترل است." },
];

const steps = [
  ["اطلاعات آموزشی", "نیمسال، رشته و درس‌های گذرانده‌شده را مشخص کنید."],
  ["تولید پیشنهادها", "سامانه محدودیت‌ها و اولویت‌های شما را بررسی می‌کند."],
  ["بررسی و تأیید", "برنامه هفتگی را ببینید، ویرایش کنید و پس از اعتبارسنجی تأیید کنید."],
];

function SchedulePreview() {
  const entries = [
    { day: "شنبه", time: "۰۸:۰۰ – ۱۰:۰۰", title: "مبانی برنامه‌نویسی", tone: "blue" },
    { day: "یکشنبه", time: "۱۰:۰۰ – ۱۲:۰۰", title: "ریاضی عمومی", tone: "violet" },
    { day: "دوشنبه", time: "۰۸:۰۰ – ۰۹:۰۰", title: "مبانی برنامه‌نویسی", tone: "blue" },
    { day: "سه‌شنبه", time: "۱۰:۰۰ – ۱۲:۰۰", title: "آزمایشگاه", tone: "mint" },
  ];

  return (
    <div className="lp-preview" aria-label="نمونه برنامه هفتگی">
      <div className="lp-preview-top">
        <div>
          <span className="lp-preview-eyebrow">پیش‌نمایش برنامه</span>
          <strong>نیمسال ۴۰۵۲</strong>
        </div>
        <span className="lp-live"><i /> برنامه پیشنهادی</span>
      </div>
      <div className="lp-preview-stats">
        <div><strong>۱۸</strong><span>واحد انتخابی</span></div>
        <div><strong>۴</strong><span>روز حضور</span></div>
        <div><strong>۰</strong><span>تداخل زمانی</span></div>
      </div>
      <div className="lp-schedule">
        <div className="lp-schedule-head"><span>روز</span><span>کلاس‌های شما</span></div>
        {entries.map((entry) => (
          <div className="lp-schedule-row" key={entry.day + entry.time}>
            <span className="lp-schedule-day">{entry.day}</span>
            <div className={`lp-class-card ${entry.tone}`}>
              <strong>{entry.title}</strong>
              <span>{entry.time}</span>
            </div>
          </div>
        ))}
      </div>
      <div className="lp-preview-foot"><span className="lp-check"><CheckIcon /></span> بدون تداخل و مطابق پیش‌نیازها</div>
      <div className="lp-orbit lp-orbit-one" />
      <div className="lp-orbit lp-orbit-two" />
    </div>
  );
}

export default function LandingPage() {
  return (
    <main className="landing-page" dir="rtl">
      <header className="lp-header">
        <a className="lp-brand" href="/" aria-label="Smart Planner">
          <span className="lp-brand-mark">S</span>
          <span>Smart<span>Planner</span></span>
        </a>
        <nav className="lp-nav" aria-label="ناوبری اصلی">
          <a href="#features">قابلیت‌ها</a>
          <a href="#how-it-works">نحوه کار</a>
          <a href="#universities">برای دانشگاه‌ها</a>
        </nav>
        <div className="lp-header-actions">
          <a className="lp-login" href="/student">ورود دانشجو</a>
          <a className="lp-header-cta" href="/admin">پنل دانشگاه <ArrowIcon /></a>
        </div>
      </header>

      <section className="lp-hero">
        <div className="lp-hero-glow" />
        <div className="lp-hero-inner">
          <div className="lp-hero-copy">
            <div className="lp-kicker"><span /> انتخاب واحد، هوشمندتر از همیشه</div>
            <h1>انتخاب واحدی که<br /><em>با برنامه شما</em> پیش می‌رود.</h1>
            <p className="lp-hero-description">
              Smart Planner دستیار هوشمند انتخاب واحد دانشگاهی است؛
              برنامه‌ای هماهنگ با پیش‌نیازها، زمان‌بندی کلاس‌ها و اولویت‌های شما.
            </p>
            <div className="lp-hero-actions">
              <a className="lp-primary-button" href="/student">شروع برنامه‌ریزی <ArrowIcon /></a>
              <a className="lp-text-button" href="#how-it-works">ببینید چطور کار می‌کند <span>←</span></a>
            </div>
            <div className="lp-trust-line">
              <span className="lp-avatar-stack"><i>د</i><i>م</i><i>ا</i></span>
              <span>برای تجربه بهتر انتخاب واحد<br /><strong>دانشجویان و دانشگاه‌ها</strong></span>
            </div>
          </div>
          <div className="lp-hero-visual">
            <div className="lp-visual-grid" />
            <SchedulePreview />
            <div className="lp-floating-note lp-note-top"><span>✓</span><div><strong>تداخل زمانی ندارید</strong><small>برنامه اعتبارسنجی شده است</small></div></div>
            <div className="lp-floating-note lp-note-bottom"><span className="lp-note-spark">✦</span><div><strong>۳ برنامه پیشنهادی</strong><small>متناسب با اولویت‌های شما</small></div></div>
          </div>
        </div>
        <div className="lp-hero-bottom"><span>یک انتخاب دقیق، یک نیمسال آسوده‌تر</span><span className="lp-scroll-mark">SCROLL <i /></span></div>
      </section>

      <section className="lp-audience-strip" aria-label="مخاطبان سامانه">
        <span>یک راهکار، دو تجربه هدفمند</span>
        <strong><b>✳</b> تجربه ساده‌تر برای دانشجویان</strong>
        <strong><b>⌘</b> مدیریت منظم‌تر برای دانشگاه‌ها</strong>
      </section>

      <section className="lp-section lp-features" id="features">
        <div className="lp-section-heading">
          <span className="lp-section-kicker">امکانات کلیدی</span>
          <h2>از انتخاب درس تا برنامه نهایی،<br /><em>همه‌چیز هماهنگ است.</em></h2>
          <p>به‌جای بررسی دستی ده‌ها حالت، روی انتخابی تمرکز کنید که با شرایط آموزشی و ترجیحات شما سازگار است.</p>
        </div>
        <div className="lp-feature-grid">
          {features.map((feature) => (
            <article className="lp-feature-card" key={feature.number}>
              <span className="lp-feature-number">{feature.number}</span>
              <div className="lp-feature-icon">{feature.number === "۰۱" ? "✳" : feature.number === "۰۲" ? "⌁" : "▦"}</div>
              <h3>{feature.title}</h3>
              <p>{feature.text}</p>
              <span className="lp-feature-line" />
            </article>
          ))}
        </div>
      </section>

      <section className="lp-how" id="how-it-works">
        <div className="lp-how-inner">
          <div className="lp-how-heading">
            <span className="lp-section-kicker">فرآیندی روشن و ساده</span>
            <h2>سه قدم تا یک<br /><em>برنامه مطمئن.</em></h2>
            <p>تصمیم نهایی همیشه با شماست؛ Smart Planner مسیر رسیدن به آن را ساده‌تر می‌کند.</p>
            <a className="lp-dark-button" href="/student">ساخت برنامه من <ArrowIcon /></a>
          </div>
          <div className="lp-steps">
            {steps.map(([title, text], index) => (
              <div className="lp-step" key={title}>
                <span className="lp-step-index">۰{index + 1}</span>
                <div><h3>{title}</h3><p>{text}</p></div>
                {index < 2 && <span className="lp-step-connector" />}
              </div>
            ))}
          </div>
        </div>
      </section>

      <section className="lp-universities" id="universities">
        <div className="lp-university-card">
          <div className="lp-university-copy">
            <span className="lp-section-kicker">ویژه دانشگاه‌ها و مراکز آموزش عالی</span>
            <h2>فرآیند انتخاب واحد را<br /><em>یکپارچه مدیریت کنید.</em></h2>
            <p>با مدیریت متمرکز رشته‌ها، نیمسال‌ها، دروس، گروه‌ها و زمان‌بندی کلاس‌ها، زیرساختی منظم برای انتخاب واحد هوشمند فراهم کنید.</p>
            <a className="lp-primary-button" href="/admin">ورود به پنل مدیریت <ArrowIcon /></a>
          </div>
          <div className="lp-university-visual" aria-hidden="true">
            <div className="lp-campus-card"><span>SMART PLANNER</span><strong>مدیریت آموزشی<br />در یک نگاه</strong><div className="lp-campus-bars"><i /><i /><i /><i /><i /></div><small>COURSE MANAGEMENT SYSTEM</small></div>
            <span className="lp-campus-orbit" />
          </div>
        </div>
      </section>

      <section className="lp-final-cta">
        <span className="lp-section-kicker">نیمسال بعدی را هوشمندانه شروع کنید</span>
        <h2>آماده‌اید انتخاب واحد را<br /><em>ساده‌تر تجربه کنید؟</em></h2>
        <p>از همین حالا برنامه‌ریزی را شروع کنید.</p>
        <a className="lp-primary-button" href="/student">ورود به Smart Planner <ArrowIcon /></a>
      </section>

      <footer className="lp-footer">
        <a className="lp-brand" href="/"><span className="lp-brand-mark">S</span><span>Smart<span>Planner</span></span></a>
        <span>دستیار هوشمند برنامه‌ریزی آموزشی</span>
        <span>© Smart Planner</span>
      </footer>
    </main>
  );
}
