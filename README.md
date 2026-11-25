# نظام إدارة الطوابير (Queue Management System)

برنامج ويب محلي لإدارة طوابير العملاء: شاشة لمس لحجز الدور، شاشة عرض للرقم
الحالي، شاشة للموظف لنداء الأرقام، وتقارير يومية. يعمل على جهاز كمبيوتر واحد
داخل المكان، بدون إنترنت، وقاعدة البيانات ملف SQLite محلي.

## الصفحات

| الصفحة | الرابط | الاستخدام |
|---|---|---|
| شاشة حجز الدور | `/kiosk.html` | شاشة اللمس: العميل يختار الخدمة ويتطبع له تذكرة برقم |
| شاشة العرض | `/display.html` | شاشة كبيرة تعرض الرقم الحالي لكل شباك مع صوت تنبيه |
| شاشة الموظف | `/staff.html` | التالي، إعادة النداء، إنهاء، لم يحضر، تحويل لخدمة أخرى |
| الإعدادات والتقارير | `/admin.html` | إدارة الخدمات والشبابيك والتقرير اليومي |

## التشغيل

1. ثبّت **.NET 10 SDK** من https://dotnet.microsoft.com/download
2. من مجلد المشروع:

```bash
dotnet run
```

3. افتح المتصفح على `http://localhost:5000`

الأرقام ترجع تلقائياً للرقم 1 كل يوم جديد.

## تشغيله كبرنامج دائم على Windows

نشر نسخة تنفيذية واحدة:

```bash
dotnet publish -c Release -r win-x64 --self-contained true -o publish
```

ثم شغّل `publish\QueueSystem.exe`. لتشغيله تلقائياً مع بدء Windows ضع اختصاراً
للملف في مجلد `shell:startup`.

## الطابعة الحرارية

- ثبّت الطابعة في Windows بتعريفها العادي واجعلها **الطابعة الافتراضية**.
- شاشة الحجز تطبع التذكرة تلقائياً بعد كل ضغطة (مقاس الورق 80 مم).
- لإلغاء نافذة اختيار الطابعة في كل مرة: شغّل المتصفح بوضع kiosk printing،
  مثلاً Chrome بالخيار `--kiosk-printing` مع فتح صفحة `kiosk.html`.

## جهاز النداء الخارجي (Now Serving)

الأجهزة المذكورة من العميل من نوع Marvel. ربط جهاز النداء الخارجي يعتمد على
وجود تعريف أو SDK للجهاز. الكود جاهز لذلك عن طريق الواجهة
`Services/ICallDevice.cs`: عند توفر الـ SDK ننفذ الواجهة ونغير سطراً واحداً في
`Program.cs`. حالياً شاشة العرض تغطي نفس الوظيفة.

## الخدمات الافتراضية

صراف (A)، خدمة VIP (V)، فتح حساب (H) — وتتعدل كلها من صفحة الإعدادات.

## هيكل المشروع

```
Program.cs              تشغيل التطبيق وتسجيل الخدمات
Models/                 Service, Counter, Ticket
Data/                   AppDbContext (EF Core + SQLite) وبيانات البداية
Services/               QueueService (منطق الطوابير) و ICallDevice
Endpoints/              API: الطوابير، الإعدادات، التقارير
wwwroot/                الصفحات الأربع (HTML/CSS/JS بدون أي مكتبات خارجية)
```

## ملاحظات تقنية

- .NET 10 + ASP.NET Core Minimal APIs + Entity Framework Core (SQLite).
- الترقيم لكل خدمة في اليوم بشكل مستقل، ومحمي من التكرار عند ضغط جهازين في
  نفس اللحظة.
- واجهة الصفحات عربية RTL، وحرف التذكرة لاتيني لتفادي مشاكل خطوط الطابعات
  الحرارية.

---

# Queue Management System (English)

A local web app for customer queue management: a touch kiosk that issues
numbered tickets, a big "now serving" display with a chime, a staff console
(next / recall / complete / no-show / transfer), and a daily report.

- **Stack:** .NET 10, ASP.NET Core minimal APIs, EF Core with a local SQLite
  file, plain HTML/JS pages (no frontend build step).
- **Run:** install the .NET 10 SDK, then `dotnet run` and open
  `http://localhost:5000`.
- **Printing:** kiosk tickets print automatically to the Windows default
  printer (80 mm thermal layout). Use the browser's `--kiosk-printing` mode
  to skip the print dialog.
- **External call device:** wire the Marvel device SDK by implementing
  `Services/ICallDevice.cs` and registering it in `Program.cs`.
