HOTEL RESERVATION - AUTOMATED TESTS (TC-01 to TC-05, Room and Room Type Management)

What it does
  Runs 5 Playwright + NUnit tests against your running website, saves a screenshot of
  each test in the "results" folder, and writes the real results and screenshots into
  a copy of the Word document: TESTQUA_Hotel_Reservation_Test_Plan_FINAL.docx

Before you start (once)
  1. .NET 8 SDK installed (the same one your website uses).
  2. Microsoft Edge installed (the tests use it; to use Chrome, set "BrowserChannel": "chrome"
     in testsettings.json).
  3. Your database is created from hotel_db.sql (accounts: manager / Manager@123 and
     reception / Reception@123).

Steps
  1. Start your website (Visual Studio Run, or "dotnet run" in the website folder).
     Look at the address it prints, for example http://localhost:5080
  2. Open testsettings.example.json and make "BaseUrl" the same address (no slash at the end).
     Change the passwords there if your accounts use different ones.
  3. Unzip this folder anywhere (not inside the website folder).
     The Word file TESTQUA_Hotel_Reservation_Test_Plan_Checkpoint1.docx must stay in this
     folder next to testsettings.json.
  4. Close the Word file if it is open.
  5. Open PowerShell or Terminal in this folder and run:
         dotnet test
     (the first run downloads the packages, so keep internet on)
  6. A browser window opens and clicks through the 5 tests by itself.
     Wait until the terminal prints "Document written: ...".
  7. Open TESTQUA_Hotel_Reservation_Test_Plan_FINAL.docx and check Section 7.1, Section 8
     (TC-01 to TC-05) and Section 9.
  8. Send the FINAL.docx. Do not send this project unless asked. If you must, delete the
     "bin" and "obj" folders first.

If something goes wrong
  - A test says FAIL: read its "Actual Result" in the document. It says which step did not
    match. Do not change it to PASS. Either fix the website or tell me the message.
  - "Timeout" or "locator" error: the page has a different field or button name. Send me
    the error text and I will fix the selector.
  - Build error: send me the text of the error.
  - You can run again any time. The tests add new records (names start with QA Type,
    QA Used) so the data keeps growing a little. That is normal.

Website System link: 
https://github.com/Kenncao0917/HotelReservation
