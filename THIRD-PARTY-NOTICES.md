# Third-Party Notices — CINEOPS · MERKÜT v1.0.0

CINEOPS · MERKÜT v1.0.0 is built with 100% pure C# on .NET 8 and uses the following open-source / redistributable Microsoft runtime components:

1. **.NET 8 Runtime & Windows Forms (`Microsoft.NETCore.App` / `Microsoft.WindowsDesktop.App`)**
   - Copyright (c) .NET Foundation and Contributors
   - License: MIT License (`https://github.com/dotnet/runtime/blob/main/LICENSE.TXT`)

2. **Microsoft Edge WebView2 SDK (`Microsoft.Web.WebView2`)**
   - Copyright (c) Microsoft Corporation
   - License: Microsoft Edge WebView2 License (BSD-style redistributable SDK)

---
No external binary scanners (no Nmap, WinPcap/Npcap, Python, or OpenSSL executables) are bundled or invoked. All cinema discovery protocols (SNMPv1/v2c, NetBIOS, Sony SMS/SDAP/SDCP, Dolby SMI/IMS/CP750/CP850/CP950, Barco ICMP/REST, NEC Binary, Christie, GDC, Qube), OpenXML `.xlsx` Digital Cinema Info Form generation, and ASN.1 DER X.509 (`OID 2.5.4.46` `dnQualifier`) parsers are implemented natively in C#.
