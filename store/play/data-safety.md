# Google Play — Data safety, content and declarations

## Data safety
- **Does your app collect or share any of the required user data types?** No.
  - The app has no account, no analytics, no crash reporter, no advertising SDK and no third-party SDK.
  - Tasks, messages and identity stay on the device; what is shared with team members travels as
    end-to-end encrypted envelopes through the user-configured router (`server.tc0.it`), which cannot
    read it. Nothing is sent to the developer.
- **Is all of the user data collected by your app encrypted in transit?** Yes (end-to-end encrypted).
- **Do you provide a way for users to request that their data be deleted?** Yes — uninstalling the app
  deletes the local data; there is no server-side account. (Data already shared with other members stays
  on their devices.)
- **Data used for tracking:** No.
- **Optional features outside the app:** email notifications only through the SMTP server the user
  configures; calendar export is a local `.ics` file.

## App content
- **Privacy policy URL:** https://github.com/Graphene-Lab/team-to-do/blob/main/docs/privacy.md
- **App access:** all functionality is available without special access (no login; the identity is
  created locally on first start).
- **Ads:** no ads.
- **Content rating questionnaire:** Productivity app, no objectionable content, no violence, no
  gambling, no user-generated content shown to the public (messages are exchanged only between
  contacts/team members). Expected rating: Everyone / 3+.
- **Target audience:** 18+ (business / professional users).
- **News app:** no. **Government app:** no. **COVID-19:** no. **Financial features:** no. **Health:** no.
- **Category:** Productivity (application type: App). **Tags:** Productivity, Business, Task management.
- **Contact email:** the Play Console account email (or an address on graphenelab.it chosen by the owner).
- **Website:** https://graphenelab.it/index-it.html
- **Languages of the listing:** Italian (default), English.

## Upload key (Play App Signing)
- Upload keystore: `my-release-key.jks` (alias `release-key`, PKCS12), certificate SHA-256
  `95:94:6B:99:6D:4D:1E:6E:9D:A0:7F:C2:FA:B8:96:6A:37:6A:15:29:8A:93:62:7C:5F:B7:1A:A1:B3:62:9D:A2`
  (the same certificate as `upload_certificate.pem`).
- Stored as repository secrets `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASS`,
  `ANDROID_STORE_PASS`; the release workflow signs the APK and the AAB (`.aab` asset of the GitHub
  release) with it.
- The version code comes from the tag: `v1.0.11` → versionName `1.0.11`, versionCode `10011`.

## Graphics (in `store/play/graphics/`)
- `icon-512.png` — 512×512, 32-bit PNG, no transparency (from `source/team_to_do_ico.png`).
- `feature-1024x500.png` — feature graphic (from `source/team_to_do_banner.png`).
- `screenshots/en/phone-01..06.png` — 1080×1920 (9:16), captured on the Android emulator
  (Pixel 7, API 35) with the app localised in English: Assigned to me, task detail, team, chat,
  to accept, notifications. Used for the English (en-US) listing.
- `screenshots/it/phone-01..06.png` — same screens, same order, with the app localised in Italian.
  Used for the default (Italian) listing.
- Listing texts (SEO): `store/play/listing-it.md` and `store/play/listing-en.md`; the GitHub link
  is in the full description of both (Play allows links there, not in the name or short description).
