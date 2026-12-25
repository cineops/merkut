<div align="center">

<img src="src/CineOPS.Merkut/Assets/merkut-icon-256.png" width="92" height="92" alt="CineOPS MERKÜT Emblem" />

# CINEOPS · MERKÜT (`v1.0.0`)

**Sinema Projeksiyon Ağları İçin Cihaz Keşif, Sertifika Toplama ve Dijital Sinema Bilgi Formu (DRF) Otomasyon Aracı**  
*Network Discovery, Certificate Retrieval & Digital Cinema Readiness Form (DRF) Automation Utility*

[![Platform: Windows 10 / 11 x64](https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011%20(x64)-0078D4.svg)](https://www.cineops.com.tr/merkut)
[![Languages: TR · EN · DE · ES](https://img.shields.io/badge/Languages-TR%20%C2%B7%20EN%20%C2%B7%20DE%20%C2%B7%20ES-FF2800.svg)](#multilingual-overview)
[![Privacy: 100% Booth LAN Offline](https://img.shields.io/badge/Booth%20Safe-100%25%20Local%20LAN-16a34a.svg)](PRIVACY.md)

[**🇹🇷 Türkçe**](#turkce) · [**🇬🇧 English**](#english) · [**🇩🇪 Deutsch**](#deutsch) · [**🇪🇸 Español**](#espanol) · [**www.cineops.com.tr/merkut**](https://www.cineops.com.tr/merkut)

</div>

---

<a id="turkce"></a>
## 🇹🇷 Türkçe — CineOPS MERKÜT

> *Türk mitolojisinde **Merküt**, göğün en üst katından her şeyi gören ve iz süren Gök Kartalı'dır. CineOPS MERKÜT, projeksiyon ağınızdaki tüm cihazları aynı keskinlikle tarar ve envanterinizi tek çatı altında toplar.*

- **Seans-Güvenli Ağ Keşfi (`Show-Safe Mode`):** Harici Nmap, WinPcap veya Python gerektirmeden projeksiyon ağındaki sinema sunucularını (Sony `XCT-S10/M10`, Dolby/Doremi `DSS200 CAT745/862` & `IMS1000/2000/3000`, Barco `ICMP`, GDC, Christie `IMB`, Qube), DCI projektörleri ve ses işlemcilerini otomatik olarak tarar, salon bazında eşleştirir.
- **Doğrudan `.PEM` Sertifika Çekme:** Tespit edilen medya bloklarından X.509 `.pem` sertifika zincirlerini ve `dnQualifier` parmak izlerini doğrudan ve düzenli biçimde toplar.
- **Dijital Sinema Bilgi Formu (`.XLSX` / DRF) & `BAKSI` Ekosistem Çıktısı:** Toplanan cihaz, koltuk, format (`2D / 3D / 4DX / ScreenX / IMAX / Infinity Vision`) ve ses (`5.1 / 7.1 / Atmos`) verilerini **CineOPS Dijital Sinema Bilgi Formu (`.xlsx`)**, yazdırılabilir A4 **PDF** ve **`CineOPS BAKSI v1.4.0+`** ile tek tıkla içeri alınabilen **`cineops_cinema.json`** manifestli **`.ZIP`** paketi olarak dışa aktarır.
- **Kalıcı Envanter & Donanım Farklılığı Uyarısı:** Salonları ve `.PEM` sertifikalarını yerel olarak hatırlar; sonraki taramalarda değişen veya yanıt vermeyen cihazları otomatik raporlar.

---

<a id="english"></a>
## 🇬🇧 English — CineOPS MERKÜT

> *In Turkic mythology, **Merküt** is the Sky Eagle watching from the highest realm with unfailing sight. CineOPS MERKÜT scans your projection network with the same precision, bringing every device and certificate into clear view.*

- **Show-Safe Network Discovery:** Automatically scans and inventories cinema servers, Media Blocks, projectors, and audio processors across air-gapped projection VLANs with zero external dependencies (no Nmap, WinPcap, or Python required).
- **Certificate Retrieval:** Pulls `.pem` X.509 device certificate chains directly from discovered Media Blocks in a clean, auditorium-grouped workflow.
- **DRF / Digital Info Form (`.XLSX`) & `BAKSI` Ecosystem Export:** Compiles hardware, seat count, format, and audio data into ready-to-share Excel (`.xlsx`) Digital Cinema Info Forms, A4 PDF reports, and `.ZIP` bundles (with `cineops_cinema.json` for 1-click cinema import into **CineOPS BAKSI**).
- **Multiplex Ready & Zero Telemetry:** Eliminates manual inventory tracking across multi-screen venues while keeping 100% of IPs, credentials, and `.pem` files strictly on your local workstation.

---

<a id="deutsch"></a>
## 🇩🇪 Deutsch — CineOPS MERKÜT

> *In der türkischen Mythologie ist **Merküt** der Himmelsadler, der aus höchster Höhe alles überblickt. CineOPS MERKÜT durchsucht Ihr Projektionsnetzwerk mit derselben Präzision und bündelt Ihr gesamtes Inventar an einem Ort.*

- **Netzwerkerkennung:** Scannt und listet automatisch Kinoserver, Media Blocks, Projektoren und Tonprozessoren im Technikraum – vorstellungssicher und komplett ohne Drittanbieter-Treiber.
- **Zertifikatsabruf:** Lädt `.pem`-Zertifikate direkt und strukturiert von den erkannten Media Blocks herunter.
- **DRF-Automatisierung & `BAKSI`-Integration:** Bereitet erfasste Geräte- und Saaldaten als formatiertes Excel-Infoformular (`.xlsx`), A4-PDF und `.ZIP`-Paket (direkt importierbar in **CineOPS BAKSI**) auf.

---

<a id="espanol"></a>
## 🇪🇸 Español — CineOPS MERKÜT

> *En la mitología túrquica, **Merküt** es el Águila del Cielo que todo lo observa desde las alturas. CineOPS MERKÜT escanea tu red de proyección con la misma precisión y centraliza todo tu inventario.*

- **Descubrimiento de Red:** Escanea e inventaría automáticamente servidores de cine, Media Blocks, proyectores y procesadores de sonido conectados en la sala técnica.
- **Obtención de Certificados:** Recupera certificados `.pem` directamente desde los Media Blocks detectados de forma ordenada por sala.
- **Automatización DRF e Integración `BAKSI`:** Compila y empaqueta los datos de red y hardware en Formulario Digital Excel (`.xlsx`), informe A4 PDF y paquete `.ZIP` compatible con **CineOPS BAKSI**.

---

## Gizlilik / Privacy

`CINEOPS · MERKÜT` tamamen yerel projeksiyon ağı (LAN) içinde çalışır; hiçbir IP adresi, cihaz şifresi, seri numarası veya `.PEM` sertifikası dış sunuculara gönderilmez. Ayrıntılar için bkz. [`PRIVACY.md`](PRIVACY.md) ve [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md).
