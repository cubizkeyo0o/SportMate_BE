# Development seed data

Two independent scripts fill a **local development** database. Neither is a migration, the API never runs them, and the automated tests do not use them. Never run them against a production database.

- [`dev-sample-data.sql`](#dev-sample-datasql): accounts for every role (all can log in), sport profiles, venues (courts) with several court units, bookings and play requests. Start here.
- [`dev-court-discovery.sql`](#dev-court-discoverysql): edge cases for court discovery (a court with no court units, one with no hours, an inactive court).
- [`dev-venue-photos.sql`](#dev-venue-photossql): 13 more venues, and photos for them and for the active venues of the two scripts above (20 venues with photos). Run it after `dev-sample-data.sql`.

They are all run the same way (see [Running a script](#running-a-script)) and can be run in either order, as often as you like.

## dev-sample-data.sql

### Accounts

Every account logs in with the development password **`SportMate@123`**.

| Email | Name | Role | Status | Sport profiles (skill 1–5) |
|---|---|---|---|---|
| `admin@sportmate.local` | SportMate Admin | Admin | Active | Tennis 3 |
| `owner.minh@sportmate.local` | Trần Quang Minh | CourtOwner | Active | Volleyball 3, Tennis 3 |
| `owner.lan@sportmate.local` | Phạm Ngọc Lan | CourtOwner | Active | Badminton 5 |
| `an.nguyen@sportmate.local` | Nguyễn Văn An | User | Active | Football 3, Badminton 2, Volleyball 2 |
| `binh.le@sportmate.local` | Lê Thanh Bình | User | Active | Football 3, Tennis 4, Pickleball 3 |
| `chi.tran@sportmate.local` | Trần Thị Chi | User | Active | Badminton 4, Volleyball 3, Table Tennis 3 |
| `duc.pham@sportmate.local` | Phạm Minh Đức | User | Active | Football 4, Basketball 4, Tennis 2 |
| `linh.vo@sportmate.local` | Võ Thùy Linh | User | Active | Tennis 3, Badminton 3, Pickleball 2 |
| `khoa.dang@sportmate.local` | Đặng Anh Khoa | User | **Suspended** | Football 2 |

### Courts (venues) and court units

All courts use `Asia/Ho_Chi_Minh` and are open every day 06:00–22:00, except where noted. Each court has court units (the bookable courts, one sport each). Prices are VND per hour: the default price of each court unit, then the time-of-week price periods.

| Court | Owner | City | Court units (default price) | Notes |
|---|---|---|---|---|
| Thao Dien Sports Hub | Minh | Ho Chi Minh City | Pitch A, Pitch B (football 350,000); Basketball Court 220,000; Volleyball Court 180,000 | 07:00–23:00 at weekends |
| Phu Nhuan Pickleball & Tennis | Minh | Ho Chi Minh City | Pickleball 1, 2, 3 (130,000); Tennis Court 160,000 | |
| Ba Dinh Badminton Hall | Lan | Hanoi | Court 1, 2, 3 (badminton 110,000); VIP Court (badminton 150,000); Table 1, 2 (table tennis 70,000) | |
| Tay Ho Tennis Court | Lan | Hanoi | Court 1, Court 2 (tennis 180,000) | |
| My Khe Beach Volleyball | Lan | Da Nang | Sand Court 1, Sand Court 2 (volleyball 150,000) | 05:30–19:00 |
| Go Vap Mini Pitch | Minh | Ho Chi Minh City | Pitch 1 (football 300,000) | **Inactive**: hidden from discovery |

Price periods (court-local):

| Court units | Days | Time | Price |
|---|---|---|---|
| Thao Dien Pitch A and Pitch B | Mon–Fri | 17:00–23:00 | 450,000 |
| Thao Dien Pitch A and Pitch B | Sat–Sun | 07:00–23:00 | 450,000 |
| Thao Dien Basketball Court | Mon–Fri | 17:00–22:00 | 260,000 |
| Thao Dien Volleyball Court | Sat–Sun | 07:00–23:00 | 220,000 |
| Phu Nhuan Pickleball 1, 2, 3 | every day | 17:00–22:00 | 160,000 |
| Phu Nhuan Tennis Court | Sat–Sun | 06:00–22:00 | 200,000 |
| Ba Dinh Court 1, 2, 3 | every day | 06:00–08:00 | 90,000 |
| Ba Dinh Court 1, 2, 3 | Mon–Fri | 17:00–21:00 | 140,000 |
| Ba Dinh VIP Court | Mon–Fri | 17:00–21:00 | 190,000 |
| Tay Ho Court 1 and Court 2 | every day | 17:00–22:00 | 220,000 |
| My Khe Sand Court 1 and 2 | Sat–Sun | 05:30–19:00 | 180,000 |

### Bookings and play requests

Their times are relative to the day the script runs (court-local), so there is always history and upcoming activity:

- **Bookings** (whole 30-minute slots, totals calculated from the price periods) in every status: Completed (7 and 2 days ago), NoShow (3 days ago), Confirmed (in 1–5 days, including Minh booking Lan's court as a normal user), Cancelled by the booker, Cancelled because the hold expired, and one **Pending** hold created when the script runs (it blocks its court unit for 15 minutes, then expires). Tomorrow 18:00–19:00 both Ba Dinh Court 1 and Court 2 are booked, showing that court units of one venue are booked independently.
- **Play requests** in every status: Open with accepted and pending players, Full (1 of 1 accepted), Open with a withdrawn and a rejected player, Open with no participants (so the host can still edit every detail), Cancelled, Completed (5 days ago), and an Open request hosted by a CourtOwner.

Log in as the host (An, Chi, Binh, Linh, Duc or Minh) to see and manage participants, or as Minh, Lan or the Admin to manage courts and their bookings.

### Rerunning

Every row has a fixed id starting with `5eed0000-0000-4000-801` and is inserted or updated in place:

- Accounts get their name, phone, role, status and the development password back.
- Booking and play-request times move back around the current day. If you created bookings yourself on a seed court, a rerun may move a seed booking onto the same time; book your own tests on other times or other courts.
- Extra operating periods and price periods added to the seed courts are removed. Nothing else is dropped, truncated or deleted, and no other account, court or booking is touched.
- It runs in one transaction: if anything fails (for example a sport is missing or inactive), nothing is changed.

To own the `dev-court-discovery.sql` courts with a real login, run `dev-sample-data.sql` first and set `@owner_email = 'owner.minh@sportmate.local'` at the top of `dev-court-discovery.sql`.

## dev-court-discovery.sql

`dev-court-discovery.sql` adds courts for trying out court discovery in the app (Home → Courts → Court detail).

### What it creates

| Id | Court | Status | City | Court units, named after their sport (VND per hour) | Operating hours (court-local) |
|---|---|---|---|---|---|
| `5eed0000-0000-4000-8000-000000000001` | SportMate Tennis Center | Active | Ho Chi Minh City | Tennis 150,000; Pickleball 120,000 | Mon 06:00–12:00 **and** 16:00–22:00; Tue–Fri 06:00–22:00; Sat 07:00–23:00; Sun 07:00–22:00 |
| `5eed0000-0000-4000-8000-000000000002` | SportMate Badminton Arena | Active | Ho Chi Minh City | Badminton 100,000; Table Tennis 80,000; Basketball 180,000 | Mon–Fri 06:00–22:00; Sat–Sun 07:00–21:00 |
| `5eed0000-0000-4000-8000-000000000003` | SportMate Community Court | Active | Thu Duc City | **none** (active court with no court units) | Mon–Sat 06:00–20:00; closed Sunday |
| `5eed0000-0000-4000-8000-000000000004` | SportMate Training Court | Active | Hanoi | Badminton 90,000 | **none** (active court with no operating hours) |
| `5eed0000-0000-4000-8000-000000000005` | SportMate Closed Court | **Inactive** | Ho Chi Minh City | Tennis 140,000 | Every day 06:00–22:00 |

All courts use the `Asia/Ho_Chi_Minh` time zone. The Closed Court must not appear in `GET /api/v1/discovery/courts`, and its discovery detail endpoints return 404.

Sports are the ones seeded by the migrations, looked up by slug (`tennis`, `pickleball`, `badminton`, `table-tennis`, `basketball`); no sports are created.

The courts need an owner. By default the script creates one account for that, `dev-seed-owner@sportmate.local` (CourtOwner). **It cannot log in**: its stored password hash is intentionally invalid, so every login attempt fails. To make one of your own accounts the owner instead, register it, promote it to CourtOwner (see the backend README), and change `SET @owner_email = …` at the top of the script before running it.

### Rerunning

Safe to run as often as you like; it never creates duplicates:

- Every seed row has a fixed id starting with `5eed0000-` and is inserted or updated in place. Court units are also matched on the unique (court, name) pair.
- Rerunning restores the seed courts' details, prices, status and operating hours to the values above (for example after you edited them in the app), and replaces any extra operating periods added to the seed courts.
- It never drops, truncates or deletes anything else, and does not touch other users, courts, sports or bookings. Extra court units added to a seed court are left as they are.
- It runs in one transaction: if anything fails (for example `@owner_email` is not an active CourtOwner, or a sport is missing or inactive), nothing is changed.

To remove the seed data again, deactivate the seed courts (set `status = 2`) rather than deleting them, like any other court.

## dev-venue-photos.sql

Adds venues and photos so the venue list, venue details and the slot grid can be tried with real-looking pictures.

- **13 venues** owned by Minh (`owner.minh@sportmate.local`) or Lan (`owner.lan@sportmate.local`), so their photos can be managed in the app: Tan Binh Badminton Club, Binh Thanh Futsal, District 3 Tennis Garden, Thu Duc Pickleball Park, Go Vap Basketball Court, District 10 Table Tennis Room, Phu My Hung Sports Club, Tan Phu Volleyball Hall (Ho Chi Minh City); Cau Giay Futsal Arena, Dong Da Badminton Center, Long Bien Tennis Club, Hai Ba Trung Multi-sport (Hanoi); Son Tra Pickleball (Da Nang). Each has 2–4 court units and is open every day (06:00–22:00, some 05:30 or until 23:00). Names are made up; the streets are real, the house numbers are not.
- **Photos**: 2–3 photos of each new venue and one of each of its court units, plus photos of the active venues of `dev-sample-data.sql` (Thao Dien, Phu Nhuan, Ba Dinh, Tay Ho, My Khe) and `dev-court-discovery.sql` (Tennis Center, Badminton Arena) and their court units. A venue's first photo is its cover. Community Court and Training Court keep no photos, to try the empty state.

The photos are **stock photos from [Pexels](https://www.pexels.com/)**, free to use under the [Pexels licence](https://www.pexels.com/license/). They are linked from the Pexels image CDN (`images.pexels.com`), not copied into SportMate, so the app needs internet access to show them; each row's `credit` names its Pexels page. They show the kind of court, not the venue itself.

Rerunning updates the seed venues, court units, hours and photos in place (fixed ids starting with `5eed0000-0000-4000-802`); photos and videos you add in the app are kept. Photos of venues from the other scripts are skipped if those venues do not exist. It ends by listing the venues that have seed photos, with their number of court units, opening periods and photos.

## Running a script

Apply the migrations first (backend README), then run a script with the MySQL client that comes with MySQL Server, from the repository root. PowerShell:

```powershell
& "C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe" -u <user> -p sportmate -e "source backend/database/seed/dev-sample-data.sql"
& "C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe" -u <user> -p sportmate -e "source backend/database/seed/dev-court-discovery.sql"
& "C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe" -u <user> -p sportmate -e "source backend/database/seed/dev-venue-photos.sql"
```

`-p` prompts for the password. Use the same account and database as your `ConnectionStrings:DefaultConnection`.

In a GUI client, run the file as a **script**, not as a single statement:

- **DBeaver**: open the file in a SQL editor on the `sportmate` database and use *Execute SQL Script* (**Alt+X**). *Execute SQL Statement* (Ctrl+Enter) sends the whole file as one statement, and MySQL rejects it with `SQL Error [1064]` near the second statement (`SET @now = …`). Nothing is changed when that happens.
- **MySQL Workbench**: open the file and use *Execute* (the lightning bolt, Ctrl+Shift+Enter), not *Execute current statement*.

`dev-sample-data.sql` ends by printing how many seed rows each table has (9 users, 20 sport profiles, 6 courts, 19 court units, 42 operating periods, 103 price periods, 11 bookings, 7 play requests, 7 participants). `dev-court-discovery.sql` ends by printing each of its courts with its number of court units and operating periods:

```text
SportMate Tennis Center     Active    2  8
SportMate Badminton Arena   Active    3  7
SportMate Community Court   Active    0  6
SportMate Training Court    Active    1  0
SportMate Closed Court      Inactive  1  7
```
