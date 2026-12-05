# Android app

Phase 3. Not a module. A .NET MAUI client of the same API, with the same sign-in and the same category and account scope.

The phone only captures. Heavy OCR still runs on the desktop worker.

- Google ML Kit Document Scanner for edge detection, crop and multi-page capture.
- Add another photo before submit, so an invoice and a payment slip can share a document.
- Captures stay on the device until the API confirms them. Upload is idempotent by file hash.
- Automatic sync only when all of these hold: unmetered Wi-Fi, the device is charging, and an API health check passes (WorkManager constraints plus the health check, with backoff).
- Sync now skips the Wi-Fi and charging wait, still checks that the API is reachable, and shows an error when it is not.

Phase 0 does not include the MAUI project. The phone browser PWA, in phase 2, can snap a photo before this app exists.
