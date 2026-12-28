# User Manual — Swiss Army Knife

Welcome to the Swiss Army Knife. This manual explains, step by step, how to use each tool in the app.

> This manual is a living document: it is updated as the app adds features.

---

## Contents

1. Sketchpad
2. Tuner
3. Metronome
4. Stopwatch
5. Flashlight
6. Compass
7. Notes
8. Document reader
9. 2FA codes
10. Device status

---

## 1. Sketchpad

The sketchpad lets you draw freehand on a white surface and save your drawing as an image.

| | |
|---|---|
| ![Sketchpad](board_01.jpg) | ![Sketchpad](board_02.jpg) |

### How to use it

- Open the ☰ menu (next to the thickness control) to pick an action:
  - **Pen**: go back to drawing.
  - **Text**: add text by tapping the canvas.
  - **Colors**: pick the stroke color.
  - **Undo**: remove the last stroke or text.
  - **Clear**: erase the whole sketchpad.
  - **Save**: export the drawing as an image.
  - **Board**: switch the background (light/dark).
- Draw by dragging your finger across the white surface.
- Adjust the stroke thickness with the slider.

### Tips

- Stroke thickness is adjusted with the slider, next to the thickness label.
- The sketchpad adapts to the app's light and dark theme.
- If you change the background color, the pen adjusts its contrast automatically so it is always visible.

---

## 2. Tuner

The tuner lets you play the notes of several instruments so you can tune yours by ear. These are available:

- Acoustic and classical guitar (nylon).
- Steel guitar.
- Bass.
- Ukulele.
- Violin.
- Charango.

| | |
|---|---|
| ![Tuner](tuner_01.jpg) | ![Tuner](tuner_02.jpg) |

### How to use it

1. Pick the instrument from the list.
2. Touch the string you want to hear: it plays the reference note.
3. Adjust your instrument until the sound matches the string.

### Reference notes per instrument

| Instrument | Notes (low to high) |
|---|---|
| Nylon guitar | E2 · A2 · D3 · G3 · B3 · E4 |
| Steel guitar | E2 · A2 · D3 · G3 · B3 · E4 |
| Bass | E1 · A1 · D2 · G2 |
| Ukulele | G4 · C4 · E4 · A4 |
| Violin | G3 · D4 · A4 · E5 |
| Charango | G4 · C5 · E5 · E4 · A4 · E5 |

### Tips

- Use a quiet place to hear the note clearly.
- On the charango some strings are double (x2): they play the same note twice.

### Analog tuner (microphone)

Besides the reference tuner, the app includes a tuner that **listens** to your instrument through the microphone and detects the note being played.

| | |
|---|---|
| ![Analog tuner](tuner_analog_01.jpg) | ![Analog tuner](tuner_analog_02.jpg) |

#### How to use it

1. Open **Analog tuner** from the main menu.
2. Accept the microphone permission when asked.
3. Pluck a string and let it ring.
4. Read the detected note and the needle: green when in tune (±5 cents), orange when close (±15) and red when far.
5. Turn the peg until the needle is centered.

#### Tips

- Audio is processed on the device: it is not stored or sent.
- If your instrument is not detected, pluck harder or move closer to the microphone.
- Adjust the **sensitivity** with the ‹ › arrows if quiet notes are not detected (−40 dBFS recommended; more negative = more sensitive).
- The note is shown with its octave (for example E2, A2, G3).

---

## 3. Metronome

The metronome helps you keep a steady rhythm while you practice or play.

| | |
|---|---|
| ![Metronome](metronome_01.jpg) | ![Metronome](metronome_02.jpg) |

### How to use it

1. Adjust the speed with the BPM slider or the ‹ › arrows next to the number (one at a time); tap the number to type an exact BPM.
2. Pick the time signature with the carousel arrows: 2/4, 3/4, 4/4, 5/4, 6/8, 7/8, 9/8, 11/8 or 12/8.
3. Tap **Play** to start and **Stop** to stop it.

### Tips

- Start slow (60–80 BPM) and increase the speed gradually.
- On accented time signatures (for example 4/4), the first beat sounds stronger.

---

## 4. Stopwatch

The stopwatch measures time with laps, ideal for workouts or precise measurements.

| | |
|---|---|
| ![Stopwatch](stopwatch_01.jpg) | ![Stopwatch](stopwatch_02.jpg) |

### How to use it

- Tap the **play** button to start measuring.
- While running, the same play button records a **lap** (shows accumulated and split time).
- Tap the **stop** button to pause.
- Tap the **stop** button a second time (when stopped) to reset: it goes back to zero and clears the laps.

### Tips

- Laps are shown in the list at the bottom, from the most recent to the oldest.
- The stopwatch keeps its state while you re-enter the tool in the same session.

---

## 5. Flashlight

The flashlight turns your phone camera into a light source and also includes a screen light and emergency signals in Morse code.

| | |
|---|---|
| ![Flashlight](flashlight_01.jpg) | ![Flashlight](flashlight_02.jpg) |

### How to use it

- Tap the **flash** button to turn the camera light on or off.
- Tap **screen light** to use the white screen as a light (great for reading).
- Use **SOS** to send the SOS distress signal in Morse.
- Use **HELP** to send the HELP signal in Morse.

### Tips

- Turn off the screen light when you leave: the app restores your device's original brightness.
- Morse signals play using the flash light; tap the same button to stop them.

---

## 6. Compass

The compass shows you magnetic north and the exact angle in degrees, with smoothed readings for greater stability.

| | |
|---|---|
| ![Compass](compass_01.jpg) | ![Compass](compass_02.jpg) |

### How to use it

- Hold the phone flat: the needle points north and the angle is shown in degrees.
- The direction is shown as text (N, NE, E, SE, S, SW, W, NW).
- The tilt indicator warns you when the phone is not flat.
- Tap **My location** to see where you are: the app asks for location permission and shows latitude, longitude, altitude and approximate accuracy.

### Calibration

- Tap **Calibrate** and move the device in a figure-eight in the air while the app measures.
- Calibration takes a few seconds and improves the accuracy of the reading.

### Location

- Your position is read **only when you tap the button**: the app does not track your location in the background.
- Coordinates are shown in degrees and decimal minutes with the hemisphere, for example `S 47° 23.434'`.
- Accuracy is shown as `≈8 m`, meaning the likely radius of the error, not an interval.
- If altitude or accuracy is unavailable, it shows "not available".
- You can turn the location sensor off with the switch at the top; while it is off, the button does nothing.

---

## 7. Notes

The notes tool lets you write down ideas or any text, and keep them organized and searchable. You can also create **task lists** with checkboxes.

| | |
|---|---|
| ![Notes](notes_01.jpg) | ![Notes](notes_02.jpg) |
| ![Notes](notes_03.jpg) | ![Notes](notes_04.jpg) |

### How to use it

- The screen shows two sections: **Tasks** and **Notes**.
- Tap the **new note** button to create a note with a title and content.
- Tap the **new task** button to create a task list: give the list a name and add items with their checkbox.
- Tap **save** to save it or **back** to cancel without saving.
- Tap an existing note or task list to edit it.
- In a task list, check each item's box to mark it complete; the change is saved instantly.
- Use the magnifier to search by title or content (in lists, also by the text of their items).
- Tap the delete (trash) button to remove a note or a list; the app asks for confirmation.
- You can add a **reminder** to a note or a task list: open it, turn on the *reminder* switch and pick the date and time. The app will notify you at that moment, even if it is closed.
- The reminder is canceled automatically if you delete the note or the list.

### Tips

- Notes and lists are sorted from the most recent to the oldest.
- If a note has no title or content, it is not saved.

---

## 8. Document reader

The document reader opens and displays all kinds of files without leaving the app.

| | |
|---|---|
| ![Document reader](viewer_01.jpg) | ![Document reader](viewer_02.jpg) |

### Supported formats

| Type | Description |
|---|---|
| PDF | Shown directly. |
| DOCX / XLSX / DOC / XLS | Converted to PDF in the background and then shown. |
| CSV | The delimiter is detected (comma, semicolon or tab) and converted. |
| Text (.txt) | Shown as plain text with its file name. |

### How to use it

1. Go to the **Viewer** tab.
2. Tap the **Open file** magnifier and pick the document in the system picker.
3. The document opens on the same page (PDF, converted Excel or text).
4. You can also open it from your device's file manager by choosing **Navaja Suiza** in "Open with".

### Tips

- Office files go through a conversion; a progress indicator appears while it is prepared.
- Very large text files are not opened (size limit to protect performance).

---

## 9. 2FA codes

Generates 6-digit verification codes (TOTP) for services that ask for two-factor authentication, such as GitHub or Zoho. Everything works **offline**: secrets are stored encrypted on the device.

| | |
|---|---|
| ![2FA](totp_01_menu.jpg) | ![2FA](totp_02_scan.jpg) |
| ![2FA](totp_03_editor.jpg) | ![2FA](totp_04_list.jpg) |

### How to use it

1. Open **2FA** from the menu.
2. To add an account:
   - **Add**: type the service, the account and the Base32 secret.
   - **Scan QR**: place the code inside the frame; the **Torch** button helps in low light, or use **Scan from image** with a screenshot.
3. In **Show codes** you will see each account's code and its countdown; it renews every 30 seconds. Below the list are **Add account**, **Export** and **Import**.
4. Use **Edit** to change the service or account and **Delete** to remove it.

### Security and lock

- In **About → Security** you can create a **PIN** (at least 4 digits) and, if your phone has an enrolled fingerprint, enable **Enable biometrics**. Enabling biometrics requires verifying your fingerprint. You can use a PIN, biometrics, or both at the same time.
- With any factor enabled, opening **Show codes** or **Security** shows the lock screen, displaying **only** the methods you enabled: PIN, fingerprint, or both. You cannot change or remove the PIN, or disable biometrics, without unlocking first.
- If you have not configured any factor, the 2FA menu shows a red warning and the list offers **Continue without security**: your secrets remain unprotected until you set up a PIN and/or biometrics.
- **Progressive lockout**: after several failed PIN attempts, access is blocked for 30 s, then 5 min, 30 min and finally 1 h; the remaining time is shown on screen and persists even if you close the app.
- When switching from the list to **Viewer** or **About**, the codes are hidden and you return to the hub. When you return to Menu, open **Show codes** again to see the warning or lock screen for your configured factors. The app also locks when sent to the background or closed.

### Tips

- If you are going to uninstall the app or format your phone, **export a backup** (**Export**, inside Show codes) with a password: without it you will lose the secrets. **Import** restores them. The backup password is independent of the PIN and encrypts the JSON file (AES-GCM-256 with PBKDF2).
- Also keep the recovery codes each service gives you when enabling two-factor.
- A code that is not 2FA is reported and not added.

---

## 10. Device status

The top of the menu shows two indicators with a colored dot: **battery** and **storage**. The dot summarizes the state and the number on the right gives you the exact value, so the color is never the only information.

### What the colors mean

| Color | Meaning |
|---|---|
| Blue | Normal state |
| Orange | Warning state |
| Red | Critical state |
| Gray | The value could not be read |

A gray dot means the system did not return a reading. If it stays gray for a long time, the app may not have permission for that information.

### Battery

| Color | Charge level |
|---|---|
| Blue | 60% or more |
| Orange | Between 31% and 59% |
| Red | 30% or less |

### Storage

| Color | Free space |
|---|---|
| Blue | 5 GB or more |
| Orange | Between 2 GB and 5 GB |
| Red | Less than 2 GB |

Storage is measured in free GB, not in percentage.

Values refresh every time you open the menu, so this is not real-time monitoring.

### Tips

- The displayed number is the **available** space, not the used space. If you need the total, you will find it in your phone's settings.
- The capacity your system shows (for example 128 GB) is usually larger than the space you can actually use, because part of it is reserved for the system. That is why the numbers in the app and in the settings do not always match.

---

**About** also includes **Check for updates** (Android only, when the app was installed from Google Play): the app checks for a new version when opened and downloads it in the background without interrupting you; Google Play will ask for your confirmation to install it.

---

*End of manual. Need more help? Use the **About** section to see the app version or contact the developer.*
