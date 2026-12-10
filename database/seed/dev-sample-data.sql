-- =====================================================================================================
-- SportMate DEVELOPMENT seed data: sample accounts for every role, sport profiles, venues (courts) with
-- court units and operating hours, bookings in every status, and play requests with participants.
--
-- Development/test data only. Never run against a production database.
-- Not a migration and not run by the application or by the automated tests.
--
-- Courts are booked in 30-minute slots and priced by time of week (price periods).
--
-- Every seed account can log in with the password  SportMate@123  (development only).
--
-- Safe to run repeatedly: every row has a fixed id (prefix 5eed0000-0000-4000-801x-) and is inserted or
-- updated in place. Booking and play-request times are relative to the moment the script runs, so a
-- rerun moves them back around "today". Nothing is dropped or truncated, and no other row is changed,
-- except extra operating periods added to the seed courts (removed, like dev-court-discovery.sql does).
--
-- Requires the EF Core migrations to be applied first (the sports it uses are seeded by them).
-- See database/seed/README.md for how to run it.
-- =====================================================================================================

SET NAMES utf8mb4;

SET @now = UTC_TIMESTAMP(6);

-- All seed courts use Asia/Ho_Chi_Minh (UTC+7, no daylight saving time). @today is the court-local date;
-- court-local wall-clock times are converted to UTC by subtracting 7 hours.
SET @today = DATE(UTC_TIMESTAMP() + INTERVAL 7 HOUR);

-- ASP.NET Core Identity hash (PBKDF2) of the development password "SportMate@123".
SET @password_hash = 'AQAAAAIAAYagAAAAEGaNG3AqXMiHKbr8eNNT0BjqarYuEgfoZVsHO2pujDu+cj+obEBNCUlowN4+ldJucw==';

-- Sports seeded by the migrations, looked up by slug. A missing or inactive sport resolves to NULL and
-- makes the inserts below fail, rolling everything back.
SET @tennis       = (SELECT id FROM sports WHERE slug = 'tennis' AND is_active = 1);
SET @badminton    = (SELECT id FROM sports WHERE slug = 'badminton' AND is_active = 1);
SET @basketball   = (SELECT id FROM sports WHERE slug = 'basketball' AND is_active = 1);
SET @football     = (SELECT id FROM sports WHERE slug = 'football' AND is_active = 1);
SET @pickleball   = (SELECT id FROM sports WHERE slug = 'pickleball' AND is_active = 1);
SET @table_tennis = (SELECT id FROM sports WHERE slug = 'table-tennis' AND is_active = 1);
SET @volleyball   = (SELECT id FROM sports WHERE slug = 'volleyball' AND is_active = 1);

-- Seed account ids.
SET @admin = '5eed0000-0000-4000-8010-000000000001';
SET @minh  = '5eed0000-0000-4000-8010-000000000002';  -- CourtOwner
SET @lan   = '5eed0000-0000-4000-8010-000000000003';  -- CourtOwner
SET @an    = '5eed0000-0000-4000-8010-000000000011';
SET @binh  = '5eed0000-0000-4000-8010-000000000012';
SET @chi   = '5eed0000-0000-4000-8010-000000000013';
SET @duc   = '5eed0000-0000-4000-8010-000000000014';
SET @linh  = '5eed0000-0000-4000-8010-000000000015';
SET @khoa  = '5eed0000-0000-4000-8010-000000000016';  -- Suspended

START TRANSACTION;

-- -----------------------------------------------------------------------------------------------------
-- Users. role: 1 = User, 2 = CourtOwner, 3 = Admin. status: 1 = Active, 2 = Suspended.
-- A rerun restores name, phone, role, status and the development password.
-- -----------------------------------------------------------------------------------------------------
INSERT INTO users (id, email, password_hash, display_name, phone_number, avatar_url, role, status, created_at_utc, updated_at_utc)
VALUES
    (@admin, 'admin@sportmate.local',       @password_hash, 'SportMate Admin',  '0900000001', NULL, 3, 1, @now, @now),
    (@minh,  'owner.minh@sportmate.local',  @password_hash, 'Trần Quang Minh',  '0901234567', NULL, 2, 1, @now, @now),
    (@lan,   'owner.lan@sportmate.local',   @password_hash, 'Phạm Ngọc Lan',    '0912345678', NULL, 2, 1, @now, @now),
    (@an,    'an.nguyen@sportmate.local',   @password_hash, 'Nguyễn Văn An',    '0987000111', NULL, 1, 1, @now, @now),
    (@binh,  'binh.le@sportmate.local',     @password_hash, 'Lê Thanh Bình',    '0987000222', NULL, 1, 1, @now, @now),
    (@chi,   'chi.tran@sportmate.local',    @password_hash, 'Trần Thị Chi',     '0987000333', NULL, 1, 1, @now, @now),
    (@duc,   'duc.pham@sportmate.local',    @password_hash, 'Phạm Minh Đức',    '0987000444', NULL, 1, 1, @now, @now),
    (@linh,  'linh.vo@sportmate.local',     @password_hash, 'Võ Thùy Linh',     '0987000555', NULL, 1, 1, @now, @now),
    (@khoa,  'khoa.dang@sportmate.local',   @password_hash, 'Đặng Anh Khoa',    '0987000666', NULL, 1, 2, @now, @now)
ON DUPLICATE KEY UPDATE
    password_hash = VALUES(password_hash),
    display_name = VALUES(display_name),
    phone_number = VALUES(phone_number),
    role = VALUES(role),
    status = VALUES(status),
    updated_at_utc = @now;

-- -----------------------------------------------------------------------------------------------------
-- Sport profiles. skill_level: 1 = Beginner, 2 = Elementary, 3 = Intermediate, 4 = Advanced, 5 = Expert.
-- The unique (user_id, sport_id) index makes a rerun update the existing profile.
-- -----------------------------------------------------------------------------------------------------
INSERT INTO user_sport_profiles (id, user_id, sport_id, skill_level, created_at_utc, updated_at_utc)
VALUES
    ('5eed0000-0000-4000-8011-000000000001', @admin, @tennis,       3, @now, @now),
    ('5eed0000-0000-4000-8011-000000000002', @minh,  @volleyball,   3, @now, @now),
    ('5eed0000-0000-4000-8011-000000000003', @minh,  @tennis,       3, @now, @now),
    ('5eed0000-0000-4000-8011-000000000004', @lan,   @badminton,    5, @now, @now),
    ('5eed0000-0000-4000-8011-000000000005', @an,    @football,     3, @now, @now),
    ('5eed0000-0000-4000-8011-000000000006', @an,    @badminton,    2, @now, @now),
    ('5eed0000-0000-4000-8011-000000000007', @an,    @volleyball,   2, @now, @now),
    ('5eed0000-0000-4000-8011-000000000008', @binh,  @football,     3, @now, @now),
    ('5eed0000-0000-4000-8011-000000000009', @binh,  @tennis,       4, @now, @now),
    ('5eed0000-0000-4000-8011-000000000010', @binh,  @pickleball,   3, @now, @now),
    ('5eed0000-0000-4000-8011-000000000011', @chi,   @badminton,    4, @now, @now),
    ('5eed0000-0000-4000-8011-000000000012', @chi,   @volleyball,   3, @now, @now),
    ('5eed0000-0000-4000-8011-000000000013', @chi,   @table_tennis, 3, @now, @now),
    ('5eed0000-0000-4000-8011-000000000014', @duc,   @football,     4, @now, @now),
    ('5eed0000-0000-4000-8011-000000000015', @duc,   @basketball,   4, @now, @now),
    ('5eed0000-0000-4000-8011-000000000016', @duc,   @tennis,       2, @now, @now),
    ('5eed0000-0000-4000-8011-000000000017', @linh,  @tennis,       3, @now, @now),
    ('5eed0000-0000-4000-8011-000000000018', @linh,  @badminton,    3, @now, @now),
    ('5eed0000-0000-4000-8011-000000000019', @linh,  @pickleball,   2, @now, @now),
    ('5eed0000-0000-4000-8011-000000000020', @khoa,  @football,     2, @now, @now)
ON DUPLICATE KEY UPDATE
    skill_level = VALUES(skill_level),
    updated_at_utc = @now;

-- -----------------------------------------------------------------------------------------------------
-- Courts (venues). status: 1 = Active, 2 = Inactive. Minh owns 1, 2 and 6; Lan owns 3, 4 and 5.
-- -----------------------------------------------------------------------------------------------------
SET @c1 = '5eed0000-0000-4000-8012-000000000001';
SET @c2 = '5eed0000-0000-4000-8012-000000000002';
SET @c3 = '5eed0000-0000-4000-8012-000000000003';
SET @c4 = '5eed0000-0000-4000-8012-000000000004';
SET @c5 = '5eed0000-0000-4000-8012-000000000005';
SET @c6 = '5eed0000-0000-4000-8012-000000000006';

INSERT INTO courts (id, owner_id, name, description, address, city, latitude, longitude, time_zone_id, status, created_at_utc, updated_at_utc)
VALUES
    (@c1, @minh, 'Thao Dien Sports Hub',
     'Outdoor sports complex: two 5-a-side football pitches, a basketball court and a volleyball court. Floodlit until late.',
     '15 Thao Dien, Thu Duc City', 'Ho Chi Minh City', 10.802900, 106.738500, 'Asia/Ho_Chi_Minh', 1, @now, @now),
    (@c2, @minh, 'Phu Nhuan Pickleball & Tennis',
     'Three pickleball courts and a tennis court. Paddles and rackets for rent, free parking.',
     '88 Phan Xich Long, Phu Nhuan', 'Ho Chi Minh City', 10.799800, 106.680300, 'Asia/Ho_Chi_Minh', 1, @now, @now),
    (@c3, @lan, 'Ba Dinh Badminton Hall',
     'Indoor hall with four badminton courts on professional mats (one VIP court) and two table tennis tables.',
     '12 Doi Can, Ba Dinh', 'Hanoi', 21.035900, 105.814000, 'Asia/Ho_Chi_Minh', 1, @now, @now),
    (@c4, @lan, 'Tay Ho Tennis Court',
     'Two clay-colour hard courts by West Lake. Coaching available on request.',
     '45 Xuan Dieu, Tay Ho', 'Hanoi', 21.064800, 105.824300, 'Asia/Ho_Chi_Minh', 1, @now, @now),
    (@c5, @lan, 'My Khe Beach Volleyball',
     'Two sand courts right on My Khe beach. Opens early for sunrise games.',
     'Vo Nguyen Giap, Son Tra', 'Da Nang', 16.061200, 108.247900, 'Asia/Ho_Chi_Minh', 1, @now, @now),
    (@c6, @minh, 'Go Vap Mini Pitch',
     'Closed for turf replacement. Inactive, so it must not appear in court discovery.',
     '210 Quang Trung, Go Vap', 'Ho Chi Minh City', 10.838700, 106.665300, 'Asia/Ho_Chi_Minh', 2, @now, @now)
ON DUPLICATE KEY UPDATE
    owner_id = VALUES(owner_id),
    name = VALUES(name),
    description = VALUES(description),
    address = VALUES(address),
    city = VALUES(city),
    latitude = VALUES(latitude),
    longitude = VALUES(longitude),
    time_zone_id = VALUES(time_zone_id),
    status = VALUES(status),
    updated_at_utc = @now;

-- -----------------------------------------------------------------------------------------------------
-- Court units: the bookable courts of each venue, one sport each, named by the venue. Default prices in
-- VND per hour. Ids 8013-...001 to ...010 were court sports before court units existed and keep their ids.
-- -----------------------------------------------------------------------------------------------------
SET @cu_c1_pitch_a     = '5eed0000-0000-4000-8013-000000000001';
SET @cu_c1_basketball  = '5eed0000-0000-4000-8013-000000000002';
SET @cu_c1_volleyball  = '5eed0000-0000-4000-8013-000000000003';
SET @cu_c2_pickle_1    = '5eed0000-0000-4000-8013-000000000004';
SET @cu_c2_tennis_1    = '5eed0000-0000-4000-8013-000000000005';
SET @cu_c3_court_1     = '5eed0000-0000-4000-8013-000000000006';
SET @cu_c3_table_1     = '5eed0000-0000-4000-8013-000000000007';
SET @cu_c4_court_1     = '5eed0000-0000-4000-8013-000000000008';
SET @cu_c5_sand_1      = '5eed0000-0000-4000-8013-000000000009';
SET @cu_c6_pitch_1     = '5eed0000-0000-4000-8013-000000000010';
SET @cu_c1_pitch_b     = '5eed0000-0000-4000-8013-000000000011';
SET @cu_c2_pickle_2    = '5eed0000-0000-4000-8013-000000000012';
SET @cu_c2_pickle_3    = '5eed0000-0000-4000-8013-000000000013';
SET @cu_c3_court_2     = '5eed0000-0000-4000-8013-000000000014';
SET @cu_c3_court_3     = '5eed0000-0000-4000-8013-000000000015';
SET @cu_c3_court_vip   = '5eed0000-0000-4000-8013-000000000016';
SET @cu_c3_table_2     = '5eed0000-0000-4000-8013-000000000017';
SET @cu_c4_court_2     = '5eed0000-0000-4000-8013-000000000018';
SET @cu_c5_sand_2      = '5eed0000-0000-4000-8013-000000000019';

INSERT INTO court_units (id, court_id, name, sport_id, price_per_hour, currency, is_active, created_at_utc, updated_at_utc)
VALUES
    (@cu_c1_pitch_a,    @c1, 'Pitch A',          @football,     350000.00, 'VND', 1, @now, @now),
    (@cu_c1_pitch_b,    @c1, 'Pitch B',          @football,     350000.00, 'VND', 1, @now, @now),
    (@cu_c1_basketball, @c1, 'Basketball Court', @basketball,   220000.00, 'VND', 1, @now, @now),
    (@cu_c1_volleyball, @c1, 'Volleyball Court', @volleyball,   180000.00, 'VND', 1, @now, @now),
    (@cu_c2_pickle_1,   @c2, 'Pickleball 1',     @pickleball,   130000.00, 'VND', 1, @now, @now),
    (@cu_c2_pickle_2,   @c2, 'Pickleball 2',     @pickleball,   130000.00, 'VND', 1, @now, @now),
    (@cu_c2_pickle_3,   @c2, 'Pickleball 3',     @pickleball,   130000.00, 'VND', 1, @now, @now),
    (@cu_c2_tennis_1,   @c2, 'Tennis Court',     @tennis,       160000.00, 'VND', 1, @now, @now),
    (@cu_c3_court_1,    @c3, 'Court 1',          @badminton,    110000.00, 'VND', 1, @now, @now),
    (@cu_c3_court_2,    @c3, 'Court 2',          @badminton,    110000.00, 'VND', 1, @now, @now),
    (@cu_c3_court_3,    @c3, 'Court 3',          @badminton,    110000.00, 'VND', 1, @now, @now),
    (@cu_c3_court_vip,  @c3, 'VIP Court',        @badminton,    150000.00, 'VND', 1, @now, @now),
    (@cu_c3_table_1,    @c3, 'Table 1',          @table_tennis,  70000.00, 'VND', 1, @now, @now),
    (@cu_c3_table_2,    @c3, 'Table 2',          @table_tennis,  70000.00, 'VND', 1, @now, @now),
    (@cu_c4_court_1,    @c4, 'Court 1',          @tennis,       180000.00, 'VND', 1, @now, @now),
    (@cu_c4_court_2,    @c4, 'Court 2',          @tennis,       180000.00, 'VND', 1, @now, @now),
    (@cu_c5_sand_1,     @c5, 'Sand Court 1',     @volleyball,   150000.00, 'VND', 1, @now, @now),
    (@cu_c5_sand_2,     @c5, 'Sand Court 2',     @volleyball,   150000.00, 'VND', 1, @now, @now),
    (@cu_c6_pitch_1,    @c6, 'Pitch 1',          @football,     300000.00, 'VND', 1, @now, @now)
ON DUPLICATE KEY UPDATE
    name = VALUES(name),
    price_per_hour = VALUES(price_per_hour),
    currency = VALUES(currency),
    is_active = VALUES(is_active),
    updated_at_utc = @now;

-- -----------------------------------------------------------------------------------------------------
-- Price periods (time-of-week prices, VND per hour). Times not covered use the court unit's default price
-- above. days: comma-separated day_of_week values (0 = Sunday ... 6 = Saturday).
-- Ids are 8018-<rule no, 10 digits><day, 2 digits>. Other periods of the seed court units are removed first.
-- -----------------------------------------------------------------------------------------------------
DELETE FROM court_unit_price_periods
WHERE court_unit_id IN (SELECT id FROM court_units WHERE id LIKE '5eed0000-0000-4000-8013-%')
  AND id NOT LIKE '5eed0000-0000-4000-8018-%';

INSERT INTO court_unit_price_periods (id, court_unit_id, day_of_week, starts_at, ends_at, price_per_hour, created_at_utc, updated_at_utc)
SELECT * FROM (
SELECT CONCAT('5eed0000-0000-4000-8018-', LPAD(r.no, 10, '0'), LPAD(d.dow, 2, '0')) AS id,
       r.court_unit_id,
       d.dow,
       r.starts_at,
       r.ends_at,
       r.price_per_hour,
       @now AS created_at_utc,
       @now AS updated_at_utc
FROM (
    -- Thao Dien football pitches: weekday evenings and all weekend cost more.
    SELECT 1 AS no, @cu_c1_pitch_a AS court_unit_id, '1,2,3,4,5' AS days, '17:00:00' AS starts_at, '23:00:00' AS ends_at, 450000.00 AS price_per_hour
    UNION ALL SELECT 2, @cu_c1_pitch_a,     '0,6',           '07:00:00', '23:00:00', 450000.00
    UNION ALL SELECT 11, @cu_c1_pitch_b,    '1,2,3,4,5',     '17:00:00', '23:00:00', 450000.00
    UNION ALL SELECT 12, @cu_c1_pitch_b,    '0,6',           '07:00:00', '23:00:00', 450000.00
    UNION ALL SELECT 3, @cu_c1_basketball,  '1,2,3,4,5',     '17:00:00', '22:00:00', 260000.00
    UNION ALL SELECT 4, @cu_c1_volleyball,  '0,6',           '07:00:00', '23:00:00', 220000.00
    -- Phu Nhuan: pickleball evenings every day; tennis is dearer at weekends.
    UNION ALL SELECT 5, @cu_c2_pickle_1,    '0,1,2,3,4,5,6', '17:00:00', '22:00:00', 160000.00
    UNION ALL SELECT 13, @cu_c2_pickle_2,   '0,1,2,3,4,5,6', '17:00:00', '22:00:00', 160000.00
    UNION ALL SELECT 14, @cu_c2_pickle_3,   '0,1,2,3,4,5,6', '17:00:00', '22:00:00', 160000.00
    UNION ALL SELECT 6, @cu_c2_tennis_1,    '0,6',           '06:00:00', '22:00:00', 200000.00
    -- Ba Dinh badminton: early morning discount and weekday peak; the VIP court is dearer at peak.
    UNION ALL SELECT 7, @cu_c3_court_1,     '0,1,2,3,4,5,6', '06:00:00', '08:00:00',  90000.00
    UNION ALL SELECT 8, @cu_c3_court_1,     '1,2,3,4,5',     '17:00:00', '21:00:00', 140000.00
    UNION ALL SELECT 15, @cu_c3_court_2,    '0,1,2,3,4,5,6', '06:00:00', '08:00:00',  90000.00
    UNION ALL SELECT 16, @cu_c3_court_2,    '1,2,3,4,5',     '17:00:00', '21:00:00', 140000.00
    UNION ALL SELECT 17, @cu_c3_court_3,    '0,1,2,3,4,5,6', '06:00:00', '08:00:00',  90000.00
    UNION ALL SELECT 18, @cu_c3_court_3,    '1,2,3,4,5',     '17:00:00', '21:00:00', 140000.00
    UNION ALL SELECT 19, @cu_c3_court_vip,  '1,2,3,4,5',     '17:00:00', '21:00:00', 190000.00
    -- Tay Ho tennis: floodlit evenings.
    UNION ALL SELECT 9, @cu_c4_court_1,     '0,1,2,3,4,5,6', '17:00:00', '22:00:00', 220000.00
    UNION ALL SELECT 20, @cu_c4_court_2,    '0,1,2,3,4,5,6', '17:00:00', '22:00:00', 220000.00
    -- My Khe volleyball: weekends.
    UNION ALL SELECT 10, @cu_c5_sand_1,     '0,6',           '05:30:00', '19:00:00', 180000.00
    UNION ALL SELECT 21, @cu_c5_sand_2,     '0,6',           '05:30:00', '19:00:00', 180000.00
) AS r
JOIN (SELECT 0 AS dow UNION ALL SELECT 1 UNION ALL SELECT 2 UNION ALL SELECT 3
      UNION ALL SELECT 4 UNION ALL SELECT 5 UNION ALL SELECT 6) AS d
  ON FIND_IN_SET(d.dow, r.days) > 0
) AS src
ON DUPLICATE KEY UPDATE
    court_unit_id = VALUES(court_unit_id),
    day_of_week = VALUES(day_of_week),
    starts_at = VALUES(starts_at),
    ends_at = VALUES(ends_at),
    price_per_hour = VALUES(price_per_hour),
    updated_at_utc = @now;

-- -----------------------------------------------------------------------------------------------------
-- Operating hours, court-local. day_of_week: 0 = Sunday ... 6 = Saturday. Every seed court is open
-- every day: 06:00-22:00, except Thao Dien (07:00-23:00 at weekends) and My Khe (05:30-19:00).
-- Ids are 8014-<court no, 10 digits><day, 2 digits>. Other periods of the seed courts are removed first.
-- -----------------------------------------------------------------------------------------------------
DELETE FROM court_operating_hours
WHERE court_id IN (@c1, @c2, @c3, @c4, @c5, @c6)
  AND id NOT LIKE '5eed0000-0000-4000-8014-%';

INSERT INTO court_operating_hours (id, court_id, day_of_week, opens_at, closes_at, created_at_utc, updated_at_utc)
SELECT * FROM (
SELECT CONCAT('5eed0000-0000-4000-8014-', LPAD(c.no, 10, '0'), LPAD(d.dow, 2, '0')) AS id,
       c.id AS court_id,
       d.dow,
       CASE WHEN c.no = 5 THEN '05:30:00' WHEN c.no = 1 AND d.dow IN (0, 6) THEN '07:00:00' ELSE '06:00:00' END AS opens_at,
       CASE WHEN c.no = 5 THEN '19:00:00' WHEN c.no = 1 AND d.dow IN (0, 6) THEN '23:00:00' ELSE '22:00:00' END AS closes_at,
       @now AS created_at_utc,
       @now AS updated_at_utc
FROM (SELECT 1 AS no, @c1 AS id UNION ALL SELECT 2, @c2 UNION ALL SELECT 3, @c3
      UNION ALL SELECT 4, @c4 UNION ALL SELECT 5, @c5 UNION ALL SELECT 6, @c6) AS c
CROSS JOIN (SELECT 0 AS dow UNION ALL SELECT 1 UNION ALL SELECT 2 UNION ALL SELECT 3
            UNION ALL SELECT 4 UNION ALL SELECT 5 UNION ALL SELECT 6) AS d
) AS src
ON DUPLICATE KEY UPDATE
    day_of_week = VALUES(day_of_week),
    opens_at = VALUES(opens_at),
    closes_at = VALUES(closes_at),
    updated_at_utc = @now;

-- -----------------------------------------------------------------------------------------------------
-- Bookings. status: 1 = Pending, 2 = Confirmed, 3 = Cancelled, 4 = Completed, 5 = NoShow.
-- Times are court-local on a day relative to @today, converted to UTC. Blocking bookings (Pending and
-- Confirmed) never overlap on the same court unit. total_price is recalculated from the price periods afterwards.
-- -----------------------------------------------------------------------------------------------------
INSERT INTO bookings (id, user_id, court_id, court_unit_id, starts_at_utc, ends_at_utc, total_price, currency, status, cancellation_reason, cancelled_at_utc, created_at_utc, updated_at_utc)
SELECT * FROM (
SELECT b.id, b.user_id, cu.court_id, b.court_unit_id,
       TIMESTAMP(@today + INTERVAL b.day DAY, b.starts) - INTERVAL 7 HOUR AS starts_at_utc,
       TIMESTAMP(@today + INTERVAL b.day DAY, b.ends) - INTERVAL 7 HOUR AS ends_at_utc,
       b.total_price, 'VND' AS currency, b.status, b.reason,
       CASE WHEN b.status = 3 THEN @now - INTERVAL b.created_minutes_ago MINUTE + INTERVAL b.cancel_after_minutes MINUTE END AS cancelled_at_utc,
       @now - INTERVAL b.created_minutes_ago MINUTE AS created_at_utc,
       CASE WHEN b.status = 3 THEN @now - INTERVAL b.created_minutes_ago MINUTE + INTERVAL b.cancel_after_minutes MINUTE ELSE @now - INTERVAL b.created_minutes_ago MINUTE END AS updated_at_utc
FROM (
    -- Past: completed and no-show.
    SELECT '5eed0000-0000-4000-8015-000000000001' AS id, @an AS user_id, @cu_c1_pitch_a AS court_unit_id,
           -7 AS day, '18:00:00' AS starts, '19:30:00' AS ends, 525000.00 AS total_price, 4 AS status,
           NULL AS reason, 0 AS cancel_after_minutes, 14400 AS created_minutes_ago
    UNION ALL SELECT '5eed0000-0000-4000-8015-000000000002', @binh, @cu_c2_pickle_1,
           -3, '07:00:00', '08:00:00', 130000.00, 5, NULL, 0, 7200
    UNION ALL SELECT '5eed0000-0000-4000-8015-000000000003', @chi, @cu_c3_court_1,
           -2, '19:00:00', '21:00:00', 220000.00, 4, NULL, 0, 5760
    -- Upcoming and paid.
    UNION ALL SELECT '5eed0000-0000-4000-8015-000000000004', @an, @cu_c3_court_1,
           1, '18:00:00', '20:00:00', 220000.00, 2, NULL, 0, 1440
    UNION ALL SELECT '5eed0000-0000-4000-8015-000000000005', @duc, @cu_c1_basketball,
           2, '17:00:00', '18:30:00', 330000.00, 2, NULL, 0, 1440
    UNION ALL SELECT '5eed0000-0000-4000-8015-000000000006', @linh, @cu_c4_court_1,
           3, '06:00:00', '08:00:00', 360000.00, 2, NULL, 0, 2880
    -- A CourtOwner booking another owner's court as a normal user.
    UNION ALL SELECT '5eed0000-0000-4000-8015-000000000007', @minh, @cu_c4_court_1,
           5, '07:00:00', '08:30:00', 270000.00, 2, NULL, 0, 1440
    -- Unpaid hold created now: it blocks the court for 15 minutes, then expires.
    UNION ALL SELECT '5eed0000-0000-4000-8015-000000000008', @chi, @cu_c1_volleyball,
           4, '19:00:00', '21:00:00', 360000.00, 1, NULL, 0, 0
    -- Cancelled by the booker, and a hold that expired without payment.
    UNION ALL SELECT '5eed0000-0000-4000-8015-000000000009', @binh, @cu_c2_tennis_1,
           1, '19:00:00', '20:00:00', 160000.00, 3, 'Change of plans', 1440, 2880
    UNION ALL SELECT '5eed0000-0000-4000-8015-000000000010', @duc, @cu_c2_pickle_1,
           2, '18:00:00', '19:00:00', 130000.00, 3, 'Hold expired', 15, 1440
    -- Same time as booking 4 on another court unit of the venue: court units are booked independently.
    UNION ALL SELECT '5eed0000-0000-4000-8015-000000000011', @binh, @cu_c3_court_2,
           1, '18:00:00', '19:00:00', 140000.00, 2, NULL, 0, 1440
) AS b
JOIN court_units cu ON cu.id = b.court_unit_id
) AS src
ON DUPLICATE KEY UPDATE
    starts_at_utc = VALUES(starts_at_utc),
    ends_at_utc = VALUES(ends_at_utc),
    total_price = VALUES(total_price),
    status = VALUES(status),
    cancellation_reason = VALUES(cancellation_reason),
    cancelled_at_utc = VALUES(cancelled_at_utc),
    created_at_utc = VALUES(created_at_utc),
    updated_at_utc = VALUES(updated_at_utc);

-- Booking totals follow the pricing rule: every 30-minute slot costs half the hourly price of the price
-- period containing it on that court-local day, or half the default price (docs/BUSINESS_RULES.md 11.7).
UPDATE bookings b
JOIN court_units cu ON cu.id = b.court_unit_id
SET b.total_price = (
    SELECT ROUND(SUM(COALESCE(
               (SELECT p.price_per_hour
                FROM court_unit_price_periods p
                WHERE p.court_unit_id = cu.id
                  AND p.day_of_week = DAYOFWEEK(b.starts_at_utc + INTERVAL 7 HOUR) - 1
                  AND p.starts_at <= TIME(b.starts_at_utc + INTERVAL 7 HOUR + INTERVAL n.i * 30 MINUTE)
                  AND p.ends_at >= TIME(b.starts_at_utc + INTERVAL 7 HOUR + INTERVAL (n.i + 1) * 30 MINUTE)
                LIMIT 1),
               cu.price_per_hour)) / 2, 2)
    FROM (SELECT 0 AS i UNION ALL SELECT 1 UNION ALL SELECT 2 UNION ALL SELECT 3 UNION ALL SELECT 4
          UNION ALL SELECT 5 UNION ALL SELECT 6 UNION ALL SELECT 7 UNION ALL SELECT 8 UNION ALL SELECT 9) AS n
    WHERE b.starts_at_utc + INTERVAL n.i * 30 MINUTE < b.ends_at_utc)
WHERE b.id LIKE '5eed0000-0000-4000-8015-%';

-- -----------------------------------------------------------------------------------------------------
-- Play requests. status: 1 = Open, 2 = Full, 3 = Cancelled, 4 = Completed. Every host has a profile for
-- the sport, and every participant's skill level is within the request's range.
-- -----------------------------------------------------------------------------------------------------
SET @pr1 = '5eed0000-0000-4000-8016-000000000001';
SET @pr2 = '5eed0000-0000-4000-8016-000000000002';
SET @pr3 = '5eed0000-0000-4000-8016-000000000003';
SET @pr4 = '5eed0000-0000-4000-8016-000000000004';
SET @pr5 = '5eed0000-0000-4000-8016-000000000005';
SET @pr6 = '5eed0000-0000-4000-8016-000000000006';
SET @pr7 = '5eed0000-0000-4000-8016-000000000007';

INSERT INTO play_requests (id, creator_id, sport_id, title, description, starts_at_utc, ends_at_utc, spots_needed, min_skill_level, max_skill_level, location_name, latitude, longitude, status, cancelled_at_utc, created_at_utc, updated_at_utc)
SELECT p.id, p.creator_id, p.sport_id, p.title, p.description,
       TIMESTAMP(@today + INTERVAL p.day DAY, p.starts) - INTERVAL 7 HOUR,
       TIMESTAMP(@today + INTERVAL p.day DAY, p.ends) - INTERVAL 7 HOUR,
       p.spots, p.min_skill, p.max_skill, p.location, p.lat, p.lng, p.status,
       CASE WHEN p.status = 3 THEN 120 END,
       @now - INTERVAL p.created_minutes_ago MINUTE,
       @now
FROM (
    SELECT @pr1 AS id, @an AS creator_id, @football AS sport_id,
           '5-a-side football tomorrow night' AS title,
           'Friendly game, we have 7 players and need 3 more. Bring dark and light shirts.' AS description,
           1 AS day, '19:00:00' AS starts, '20:30:00' AS ends, 3 AS spots, 2 AS min_skill, 4 AS max_skill,
           'Thao Dien Sports Hub' AS location, 10.802900 AS lat, 106.738500 AS lng, 1 AS status,
           1440 AS created_minutes_ago
    UNION ALL SELECT @pr2, @chi, @badminton, 'Badminton doubles partner',
           'Looking for one intermediate+ partner for doubles.',
           2, '18:00:00', '20:00:00', 1, 3, NULL, 'Ba Dinh Badminton Hall', 21.035900, 105.814000, 2,
           1440
    UNION ALL SELECT @pr3, @binh, @tennis, 'Morning tennis rally',
           'Casual hitting session before work, any level welcome.',
           3, '06:00:00', '07:30:00', 1, NULL, NULL, 'Phu Nhuan Pickleball & Tennis', 10.799800, 106.680300, 1,
           1440
    UNION ALL SELECT @pr4, @linh, @pickleball, 'Beginner-friendly pickleball',
           'New to pickleball? Come learn together, paddles provided.',
           4, '17:00:00', '19:00:00', 2, 1, 3, 'Phu Nhuan Pickleball & Tennis', 10.799800, 106.680300, 1,
           180
    UNION ALL SELECT @pr5, @duc, @basketball, '3v3 basketball pickup',
           'Cancelled: not enough players this week.',
           1, '17:00:00', '18:30:00', 5, 3, 5, 'Thao Dien Sports Hub', 10.802900, 106.738500, 3,
           2880
    UNION ALL SELECT @pr6, @an, @badminton, 'Weekend badminton session',
           'Great games, thanks everyone!',
           -5, '09:00:00', '11:00:00', 1, NULL, NULL, 'Ba Dinh Badminton Hall', 21.035900, 105.814000, 4,
           11520
    UNION ALL SELECT @pr7, @minh, @volleyball, 'Sunset beach volleyball',
           'Beach volleyball at My Khe, all levels. We will split into teams of four.',
           6, '16:30:00', '18:30:00', 4, NULL, NULL, 'My Khe Beach Volleyball', 16.061200, 108.247900, 1,
           1440
) AS p
ON DUPLICATE KEY UPDATE
    sport_id = VALUES(sport_id),
    title = VALUES(title),
    description = VALUES(description),
    starts_at_utc = VALUES(starts_at_utc),
    ends_at_utc = VALUES(ends_at_utc),
    spots_needed = VALUES(spots_needed),
    min_skill_level = VALUES(min_skill_level),
    max_skill_level = VALUES(max_skill_level),
    location_name = VALUES(location_name),
    latitude = VALUES(latitude),
    longitude = VALUES(longitude),
    status = VALUES(status),
    cancelled_at_utc = VALUES(cancelled_at_utc),
    created_at_utc = VALUES(created_at_utc),
    updated_at_utc = @now;

-- -----------------------------------------------------------------------------------------------------
-- Participants. status: 1 = Pending, 2 = Accepted, 3 = Rejected, 4 = Withdrawn. Hosts never join their
-- own requests, and accepted players never exceed spots_needed (request 2 is Full with 1 of 1).
-- Request 4 intentionally has no participants, so its host can still edit every detail.
-- -----------------------------------------------------------------------------------------------------
INSERT INTO play_request_participants (id, play_request_id, user_id, status, responded_at_utc, created_at_utc, updated_at_utc)
VALUES
    ('5eed0000-0000-4000-8017-000000000001', @pr1, @duc,  2, @now - INTERVAL 10 HOUR, @now - INTERVAL 20 HOUR, @now - INTERVAL 10 HOUR),
    ('5eed0000-0000-4000-8017-000000000002', @pr1, @binh, 1, NULL,                    @now - INTERVAL 2 HOUR,  @now - INTERVAL 2 HOUR),
    ('5eed0000-0000-4000-8017-000000000003', @pr2, @linh, 2, @now - INTERVAL 6 HOUR,  @now - INTERVAL 12 HOUR, @now - INTERVAL 6 HOUR),
    ('5eed0000-0000-4000-8017-000000000004', @pr3, @duc,  4, NULL,                    @now - INTERVAL 18 HOUR, @now - INTERVAL 5 HOUR),
    ('5eed0000-0000-4000-8017-000000000005', @pr3, @linh, 3, @now - INTERVAL 4 HOUR,  @now - INTERVAL 16 HOUR, @now - INTERVAL 4 HOUR),
    ('5eed0000-0000-4000-8017-000000000006', @pr6, @chi,  2, @now - INTERVAL 7 DAY,   @now - INTERVAL 7 DAY,   @now - INTERVAL 7 DAY),
    ('5eed0000-0000-4000-8017-000000000007', @pr7, @an,   1, NULL,                    @now - INTERVAL 3 HOUR,  @now - INTERVAL 3 HOUR)
ON DUPLICATE KEY UPDATE
    status = VALUES(status),
    responded_at_utc = VALUES(responded_at_utc),
    created_at_utc = VALUES(created_at_utc),
    updated_at_utc = VALUES(updated_at_utc);

COMMIT;

-- Summary of what was seeded.
SELECT 'users' AS seeded, COUNT(*) AS `rows` FROM users WHERE id LIKE '5eed0000-0000-4000-8010-%'
UNION ALL SELECT 'user_sport_profiles', COUNT(*) FROM user_sport_profiles WHERE id LIKE '5eed0000-0000-4000-8011-%'
UNION ALL SELECT 'courts', COUNT(*) FROM courts WHERE id LIKE '5eed0000-0000-4000-8012-%'
UNION ALL SELECT 'court_units', COUNT(*) FROM court_units WHERE id LIKE '5eed0000-0000-4000-8013-%'
UNION ALL SELECT 'court_operating_hours', COUNT(*) FROM court_operating_hours WHERE id LIKE '5eed0000-0000-4000-8014-%'
UNION ALL SELECT 'court_unit_price_periods', COUNT(*) FROM court_unit_price_periods WHERE id LIKE '5eed0000-0000-4000-8018-%'
UNION ALL SELECT 'bookings', COUNT(*) FROM bookings WHERE id LIKE '5eed0000-0000-4000-8015-%'
UNION ALL SELECT 'play_requests', COUNT(*) FROM play_requests WHERE id LIKE '5eed0000-0000-4000-8016-%'
UNION ALL SELECT 'play_request_participants', COUNT(*) FROM play_request_participants WHERE id LIKE '5eed0000-0000-4000-8017-%';
