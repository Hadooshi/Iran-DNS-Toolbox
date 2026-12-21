<div align="center">

# ⚡ Iran DNS Toolbox

**ابزار سریع، سبک و هوشمند تغییر DNS و عبور از تحریم‌های اینترنتی برای ویندوز**  
*Fast, lightweight Windows DNS changer & anti-sanction utility with 48 servers and live verification.*

<br/>

[![Windows](https://img.shields.io/badge/OS-Windows%2010%20%2F%2011-0078D4?style=flat-square&logo=windows&logoColor=white)](https://microsoft.com)
[![Version](https://img.shields.io/badge/Version-2.2.2-2563EB?style=flat-square)](https://github.com/Hadooshi/Iran-DNS-Toolbox/releases/latest)
[![Servers](https://img.shields.io/badge/DNS%20Servers-48-8B5CF6?style=flat-square)](#-فهرست-۴۸-سرور-dns)
[![License](https://img.shields.io/badge/License-MIT-10B981?style=flat-square)](LICENSE)

<br/>

[![Download DNSChanger.exe](https://img.shields.io/badge/%E2%AC%87%EF%B8%8F%20%D8%AF%D8%A7%D9%86%D9%84%D9%88%D8%AF%20%D9%86%D8%B3%D8%AE%D9%87%20%D9%BE%D8%B1%D8%AA%D8%A7%D8%A8%D9%84%20(DNSChanger.exe)-2ea44f?style=for-the-badge&logo=windows&logoColor=white)](https://github.com/Hadooshi/Iran-DNS-Toolbox/releases/latest)

<br/>

[🇮🇷 راهنمای فارسی](#-راهنمای-فارسی) · [🇬🇧 English](#-english)

<br/>

<img src="assets/screenshot.png" alt="Iran DNS Toolbox UI" width="100%" />

</div>

---

<div dir="rtl" align="right">

## 🇮🇷 راهنمای فارسی

**Iran DNS Toolbox** یک ابزار سبک و مدرن برای ویندوز ۱۰ و ۱۱ است که وضعیت پینگ و سلامت پورت ۵۳ **۴۸ سرور DNS** را به‌صورت موازی بررسی می‌کند و اجازه می‌دهد تنها با **یک کلیک**، بهترین سرور را روی کارت شبکه اصلی سیستم تنظیم کنید.

> **نکته مهم:** تغییر DNS آی‌پی عمومی شما را عوض نمی‌کند؛ بلکه محدودیت‌هایی را برطرف می‌کند که در لایه DNS یا CDN اعمال شده‌اند. برای سرویس‌هایی که مستقیماً IP ایران را مسدود می‌کنند، ممکن است به ابزار تغییر IP نیاز داشته باشید.

### ✨ قابلیت‌های کلیدی

* **تک‌فایل و پرتابل:** فایل `DNSChanger.exe` بدون نیاز به نصب اجرا می‌شود و مجوز Administrator را به‌صورت خودکار درخواست می‌کند.
* **تشخیص هوشمند کارت شبکه اصلی:** کارت وای‌فای یا اترنت فیزیکی را خودکار انتخاب می‌کند و کارت‌های مجازی VPN (مانند NordVPN، OpenVPN، WireGuard، TAP و Hyper-V) را نادیده می‌گیرد.
* **سنجش سریع و واقعی:** تست موازی پینگ و پاسخ واقعی پورت ۵۳ (همراه با تشخیص Sinkhole و دستکاری ISP) + اتصال سریع‌ترین سرور با یک کلیک.
* **رابط کاربری مدرن و فارسی:** تم تاریک Fluent با چیدمان راست‌به‌چپ (RTL)، دو نمای **کارتی** و **جدولی**، تغییر تعداد ستون‌ها، مرتب‌سازی هوشمند و جستجوی فارسی/انگلیسی.
* **راستی‌آزمایی زنده ۲۰ سرویس:** بررسی واقعی حل دامنه و دسترسی وب برای سرویس‌های هوش مصنوعی، برنامه‌نویسی، طراحی، گیمینگ، رسانه، آموزش و فریلنسری.
* **تعمیر ایمن و کامل شبکه:** بازنشانی DNS (IPv4 و IPv6) تمام کارت‌های فیزیکی به حالت خودکار (DHCP)، ریست پروکسی WinHTTP و غیرفعال‌سازی پروکسی گیرکرده ویندوز، پاک‌سازی کش DNS/ARP، بازنشانی Winsock و TCP/IP و تمدید هدفمند DHCP همراه با هشدار VPN فعال.
* **DNS سفارشی و ابزارهای سریع:** ذخیره دائمی سرورهای دلخواه در فایل `custom_dns.json`، بازگشت سریع به DHCP، پاک‌سازی کش DNS و کپی سریع آی‌پی‌ها.
* **نسخه خط فرمان (CLI):** همراه با اسکریپت `DNS_Changer.bat` و بررسی آدرس‌های رمزنگاری‌شده **DoH**.

### 🚀 نحوه اجرا

**روش اول — نرم‌افزار گرافیکی (پیشنهادی)**
1. فایل **`DNSChanger.exe`** را از [صفحه Releases](https://github.com/Hadooshi/Iran-DNS-Toolbox/releases/latest) دانلود کنید.
2. برنامه را با دابل‌کلیک اجرا کنید؛ پس از بررسی خودکار سرعت سرورها، روی **اتصال** یا **سریع‌ترین سرور** کلیک کنید.

> در صورت نیاز ویندوز به پیش‌نیاز اجرا، [.NET 6.0 Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/6.0) را نصب کنید.

**روش دوم — ترمینال (CLI)**
1. فایل **`DNS_Changer.bat`** را اجرا کنید.
2. شماره سرور دلخواه (از **`1`** تا **`50`**) را وارد کرده و Enter بزنید.

### 🌐 فهرست ۴۸ سرور DNS

<details open>
<summary><b>🛡️ سرورهای رفع تحریم و گیمینگ ایران (۱۴ سرور)</b></summary>

| ردیف | نام سرویس | آی‌پی اصلی | آی‌پی ثانویه | کاربرد |
| :---: | :--- | :--- | :--- | :--- |
| **۱** | **شکن (Shecan)** | `178.22.122.100` | `185.51.200.2` | وبسایت‌ها، استیم و لانچرهای بازی |
| **۵۰** | **شکن حرفه‌ای (Shecan Pro)** | `178.22.122.101` | `185.51.200.1` | سرویس ویژه شکن (نیازمند اشتراک و ثبت IP) |
| **۲** | **رادار گیم (Radar Game)** | `10.202.10.10` | `10.202.10.11` | گیمینگ و کاهش پینگ (Xbox و PC) |
| **۳** | **الکترو (Electro)** | `78.157.42.100` | `78.157.42.101` | مچمیکینگ استیم، پلی‌استیشن و آنلاین |
| **۴** | **بگذر سرور ۱ (Begzar 1)** | `185.55.226.26` | `185.55.225.25` | دانلود بازی و لودینگ وب کامپیوتر |
| **۵** | **بگذر سرور ۲ (Begzar 2)** | `185.55.224.24` | `185.55.225.25` | دانلود بازی و وبگردی سریع |
| **۶** | **۴۰۳ آنلاین (403 Online)** | `10.202.10.202` | `10.202.10.102` | ابزارها و کتابخانه‌های برنامه‌نویسی |
| **۷** | **وانیلا (Vanilla)** | `10.139.177.21` | `10.139.177.22` | هوش مصنوعی، دانلود و بازی‌ها |
| **۸** | **هاست ایران ۱ (HostIran)** | `172.29.0.100` | `172.29.2.100` | وبسایت‌ها و اپلیکیشن‌های خارجی |
| **۹** | **هاست ایران ۲ (HostIran)** | `172.28.2.100` | `172.29.0.100` | خدمات ابری و اپلیکیشن‌ها |
| **۱۰** | **شلتر (Shelter)** | `94.103.125.157` | `94.103.125.158` | پل ارتباطی بازی‌های آنلاین و پینگ |
| **۱۱** | **بشکن (Beshkan)** | `181.41.194.177` | `181.41.194.186` | رفع تحریم Adobe، Nvidia، Unity و Intel |
| **۲۸** | **پارس آنلاین (Pars Online)** | `91.99.101.12` | — | ریزالور ضد تحریم پارس آنلاین |
| **۲۹** | **ابر باران (AbrBaran IDC)** | `172.16.1.100` | `172.16.2.100` | ضد تحریم کلاینت‌های دیتاسنتر |

</details>

<details>
<summary><b>🌍 سرورهای عمومی جهانی (۱۸ سرور)</b></summary>

| ردیف | نام سرویس | آی‌پی اصلی | آی‌پی ثانویه | توضیحات |
| :---: | :--- | :--- | :--- | :--- |
| **۱۲** | **Cloudflare** | `1.1.1.1` | `1.0.0.1` | سریع‌ترین پاسخگویی و پایداری شبکه |
| **۱۳** | **Google Public** | `8.8.8.8` | `8.8.4.4` | سازگاری حداکثری با تمام ISPها |
| **۱۴** | **Google / Level3** | `4.2.2.4` | `4.2.2.2` | پایداری بالا در مسیریابی |
| **۱۵** | **OpenDNS (Cisco)** | `208.67.222.222` | `208.67.220.220` | امنیت سایبری و پالایش شبکه سیسکو |
| **۱۶** | **Quad9** | `9.9.9.9` | `149.112.112.112` | حریم خصوصی و ضد فیشینگ |
| **۱۷** | **NTT Asia** | `129.250.35.250` | `129.250.35.251` | مسیریابی بهینه سرورهای قاره آسیا |
| **۱۸** | **Level3 Main** | `209.244.0.3` | `209.244.0.4` | ستون فقرات زیرساخت بین‌المللی |
| **۱۹** | **AdGuard Public** | `94.140.14.14` | `94.140.15.15` | مسدودسازی تبلیغات و ترکرها |
| **۲۰** | **Control D** | `76.76.2.0` | `76.76.10.0` | سرعت بالا بدون ذخیره لاگ |
| **۲۱** | **Comodo Secure** | `8.26.56.26` | `8.20.247.20` | سپر محافظت در برابر بدافزارها |
| **۲۲** | **DNS.WATCH** | `84.200.69.80` | `84.200.70.40` | بدون سانسور، سریع و بدون فیلتر |
| **۲۳** | **Alternate DNS** | `76.76.19.19` | `76.76.20.20` | حذف تبلیغات مزاحم و تسریع وب |
| **۲۴** | **Yandex Basic** | `77.88.8.8` | `77.88.8.1` | سرورهای پایه و پایدار یاندکس |
| **۲۵** | **CleanBrowsing Security** | `185.228.168.9` | `185.228.169.9` | فیلتر امنیتی ضد مخرب و فیشینگ |
| **۴۴** | **KT Korea** | `168.126.63.1` | `168.126.63.2` | پینگ بهینه بازی‌های آنلاین شرق آسیا |
| **۴۵** | **Hurricane Electric** | `74.82.42.42` | — | پایداری عالی در مسیریابی آمریکا |
| **۴۶** | **Verisign / UltraDNS** | `64.6.64.6` | `64.6.65.6` | حداکثر پایداری بدون ثبت لاگ |
| **۴۷** | **Neustar UltraDNS** | `156.154.70.1` | `156.154.71.1` | زیرساخت پایدار سازمانی بین‌المللی |

</details>

<details>
<summary><b>🔒 سرورهای حریم خصوصی و ضدسانسور (۶ سرور)</b></summary>

| ردیف | نام سرویس | آی‌پی اصلی | آی‌پی ثانویه | توضیحات |
| :---: | :--- | :--- | :--- | :--- |
| **۳۱** | **Mullvad** | `194.242.2.2` | — | فقط DoH/DoT (پورت ۴۴۳) — روی UDP/53 معمولی پاسخ نمی‌دهد |
| **۳۲** | **UncensoredDNS** | `91.239.100.100` | `89.233.43.71` | وب باز و بدون سانسور (دانمارک) |
| **۳۳** | **LibreDNS** | `116.202.176.26` | — | حریم خصوصی و امنیت بدون لاگ (آلمان) |
| **۳۴** | **DNS.SB** | `185.222.222.222` | `45.11.45.11` | ضد سانسور با پشتیبانی از DNSSEC |
| **۳۵** | **AdGuard Non-filtering** | `94.140.14.140` | `94.140.14.141` | ادگارد بدون فیلتر (حداکثر سرعت) |
| **۴۰** | **Quad9 No-Filter** | `9.9.9.10` | `149.112.112.10` | سرور سریع Quad9 بدون فیلترینگ |

</details>

<details>
<summary><b>👨‍👩‍👧 سرورهای خانواده و امنیت (۷ سرور)</b></summary>

| ردیف | نام سرویس | آی‌پی اصلی | آی‌پی ثانویه | توضیحات |
| :---: | :--- | :--- | :--- | :--- |
| **۳۶** | **Cloudflare Malware** | `1.1.1.2` | `1.0.0.2` | مسدودسازی بدافزار و سایت‌های مخرب |
| **۳۷** | **Cloudflare Family** | `1.1.1.3` | `1.0.0.3` | فیلتر محتوای نامناسب به همراه بدافزار |
| **۳۸** | **OpenDNS FamilyShield** | `208.67.222.123` | `208.67.220.123` | فیلتر محافظت خانواده سیسکو |
| **۳۹** | **AdGuard Family** | `94.140.14.15` | `94.140.15.16` | فیلتر خانوادگی به همراه حذف تبلیغات |
| **۴۱** | **Yandex Safe** | `77.88.8.88` | `77.88.8.2` | فیلتر ضد فیشینگ و مخرب یاندکس |
| **۴۲** | **Yandex Family** | `77.88.8.7` | `77.88.8.3` | فیلتر محافظت خانواده یاندکس |
| **۴۳** | **CleanBrowsing Family** | `185.228.168.168` | `185.228.169.168` | فیلتر جامع و امنیتی خانواده |

</details>

<details>
<summary><b>🏢 سرورهای داخلی ISP (۳ سرور)</b></summary>

| ردیف | نام سرویس | آی‌پی اصلی | آی‌پی ثانویه | توضیحات |
| :---: | :--- | :--- | :--- | :--- |
| **۲۶** | **پیشگامان (Pishgaman)** | `5.202.100.100` | `5.202.100.101` | شبکه پیشگامان ADSL و فیبرنوری |
| **۲۷** | **شاتل (Shatel ADSL)** | `85.15.1.14` | `85.15.1.15` | اینترنت و شبکه ADSL شاتل |
| **۳۰** | **آسیاتک (AsiaTech)** | `194.36.174.161` | `178.22.122.100` | مشترکین آسیاتک و پینگ پایین |

</details>

### 🔍 سرویس‌های بخش راستی‌آزمایی (۲۰ سرویس)

| دسته | سرویس‌ها |
| :--- | :--- |
| **هوش مصنوعی** | Antigravity، ChatGPT، Claude، Gemini، Perplexity |
| **توسعه و برنامه‌نویسی** | Google، Google Android Developers، GitHub |
| **طراحی و گرافیک** | Adobe، Nvidia |
| **رسانه و صوت** | Spotify، Spotify for Creators |
| **بازی و سرگرمی** | Epic Games Store، Steam |
| **آموزش آنلاین** | Mimo، Duolingo، Coursera |
| **فریلنسری** | Upwork، Fiverr، Freelancer |

<details>
<summary><b>🛠️ بیلد از سورس‌کد (ویژه توسعه‌دهندگان)</b></summary>

با نصب بودن **.NET 6.0 SDK**، تنها با اجرای اسکریپت زیر فایل پرتابل ساخته می‌شود:

```cmd
build.bat
```

</details>

</div>

---

<div dir="ltr" align="left">

## 🇬🇧 English

**Iran DNS Toolbox** is a fast, lightweight Windows 10/11 desktop utility that benchmarks **48 anti-sanction, global, privacy, family, and ISP DNS servers** in parallel and applies the best one to your physical network adapter in **one click**.

> **Note:** Changing DNS does not change your public IP address; it bypasses DNS- and CDN-level restrictions. Services that block Iran directly by IP may still require an IP-changing tool.

### ✨ Key Features

* **Portable Single-File App:** Run `DNSChanger.exe` with zero installation and automatic Administrator elevation.
* **Smart Physical Adapter Detection:** Automatically picks your Wi-Fi or Ethernet adapter while filtering out virtual VPN adapters (NordVPN, OpenVPN, WireGuard, TAP, Hyper-V).
* **Accurate Parallel Testing:** Tests ICMP latency and real UDP Port 53 responses (including sinkhole detection) with 1-click **Auto Fastest**.
* **Modern Fluent Dark UI:** Full RTL Persian layout, **Card** & **Table** views, adjustable column layout, smart sorting, and bilingual search.
* **Live 20-Service Verification:** Checks DNS resolution and HTTP reachability across AI, Dev, Creative, Media, Gaming, Learning, and Freelance services.
* **Safe Emergency Network Reset:** Resets IPv4/IPv6 DNS to DHCP on physical adapters, clears stuck WinHTTP/system proxies, flushes DNS & ARP caches, resets Winsock & TCP/IP stacks, and performs targeted DHCP renewal with active VPN warnings.
* **Custom DNS & Quick Tools:** Persistent custom DNS cards (`custom_dns.json`), 1-click DHCP reset, DNS flush, and quick IP copy.
* **Companion CLI:** Includes `DNS_Changer.bat` with live **DoH** endpoint checks.

### 🚀 Usage

1. Download **`DNSChanger.exe`** from [GitHub Releases](https://github.com/Hadooshi/Iran-DNS-Toolbox/releases/latest).
2. Double-click **`DNSChanger.exe`** (install [.NET 6.0 Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/6.0) if prompted).
3. Click **Connect** on any DNS server or click **Auto Fastest**.

*(CLI alternative: run `DNS_Changer.bat` and enter a server number from `1` to `50`.)*

### 📄 License

MIT License — see [LICENSE](LICENSE) for details.

</div>
