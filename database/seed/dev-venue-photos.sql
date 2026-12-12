-- =====================================================================================================
-- SportMate DEVELOPMENT seed data: venues with photos.
--
-- Development/test data only. Never run against a production database.
-- Not a migration and not run by the application or by the automated tests.
--
-- Adds 13 venues (owned by the CourtOwners Minh and Lan of dev-sample-data.sql, so they can manage the
-- photos in the app) with court units and opening hours, and photos for those venues, their court units and
-- the active venues of dev-sample-data.sql and dev-court-discovery.sql.
--
-- Photos come from Pexels (free to use under the Pexels licence, https://www.pexels.com/license/) and are
-- linked from the Pexels image CDN, not stored in SportMate; each row credits its Pexels page. They are stock
-- photos: they show what kind of court a venue has, not the venue itself.
--
-- Requires the migrations (incl. AddCourtMedia) and dev-sample-data.sql (for the owners). Photos of venues of
-- dev-sample-data.sql or dev-court-discovery.sql that do not exist are skipped.
--
-- Safe to run repeatedly: every row has a fixed id (prefix 5eed0000-0000-4000-802) and is inserted or updated
-- in place. Photos and videos you add yourself are left as they are.
-- =====================================================================================================

SET @now = UTC_TIMESTAMP(6);

-- Resolve to NULL (and the court inserts below then fail on the NOT NULL owner_id, rolling back
-- everything) if dev-sample-data.sql has not been run.
SET @minh = (SELECT id FROM users WHERE email = 'owner.minh@sportmate.local' AND role = 2 AND status = 1);
SET @lan  = (SELECT id FROM users WHERE email = 'owner.lan@sportmate.local' AND role = 2 AND status = 1);

START TRANSACTION;

-- -----------------------------------------------------------------------------------------------------
-- Venues. status 1 = Active. Names are made up; streets are real, house numbers are not.
-- -----------------------------------------------------------------------------------------------------
INSERT INTO courts (id, owner_id, name, description, address, city, latitude, longitude, time_zone_id, status, created_at_utc, updated_at_utc)
VALUES
    ('5eed0000-0000-4000-8020-000000000001', @minh, 'SportMate Tan Binh Badminton Club',
     'Four air-conditioned badminton courts with a rubber floor, near the airport. Shuttlecocks for sale at reception.',
     '12 Cong Hoa, Tan Binh District', 'Ho Chi Minh City', 10.801000, 106.653000, 'Asia/Ho_Chi_Minh', 1, @now, @now),
    ('5eed0000-0000-4000-8020-000000000002', @minh, 'SportMate Binh Thanh Futsal',
     'Two five-a-side artificial-turf pitches with floodlights and changing rooms.',
     '45 Dien Bien Phu, Binh Thanh District', 'Ho Chi Minh City', 10.801000, 106.709000, 'Asia/Ho_Chi_Minh', 1, @now, @now),
    ('5eed0000-0000-4000-8020-000000000003', @lan, 'SportMate District 3 Tennis Garden',
     'Two hard tennis courts in a quiet garden, floodlit in the evening. Ball machine for rent.',
     '88 Tran Quoc Thao, District 3', 'Ho Chi Minh City', 10.784000, 106.687000, 'Asia/Ho_Chi_Minh', 1, @now, @now),
    ('5eed0000-0000-4000-8020-000000000004', @minh, 'SportMate Thu Duc Pickleball Park',
     'Four outdoor pickleball courts next to the university village, paddles for rent.',
     '21 Vo Van Ngan, Thu Duc City', 'Ho Chi Minh City', 10.850000, 106.758000, 'Asia/Ho_Chi_Minh', 1, @now, @now),
    ('5eed0000-0000-4000-8020-000000000005', @minh, 'SportMate Go Vap Basketball Court',
     'Outdoor full court and a half court with new hoops and evening lights.',
     '150 Nguyen Oanh, Go Vap District', 'Ho Chi Minh City', 10.838000, 106.676000, 'Asia/Ho_Chi_Minh', 1, @now, @now),
    ('5eed0000-0000-4000-8020-000000000006', @lan, 'SportMate District 10 Table Tennis Room',
     'Four competition tables in an air-conditioned room. Coaching on weekday evenings.',
     '30 Thanh Thai, District 10', 'Ho Chi Minh City', 10.772000, 106.663000, 'Asia/Ho_Chi_Minh', 1, @now, @now),
    ('5eed0000-0000-4000-8020-000000000007', @lan, 'SportMate Phu My Hung Sports Club',
     'Club with a tennis court, a pickleball court and an indoor badminton court, with parking.',
     '5 Nguyen Luong Bang, District 7', 'Ho Chi Minh City', 10.729000, 106.718000, 'Asia/Ho_Chi_Minh', 1, @now, @now),
    ('5eed0000-0000-4000-8020-000000000008', @minh, 'SportMate Tan Phu Volleyball Hall',
     'Indoor hall with a volleyball court and a badminton court on a wooden floor.',
     '77 Luy Ban Bich, Tan Phu District', 'Ho Chi Minh City', 10.774000, 106.634000, 'Asia/Ho_Chi_Minh', 1, @now, @now),
    ('5eed0000-0000-4000-8020-000000000009', @lan, 'SportMate Cau Giay Futsal Arena',
     'Three floodlit artificial-turf pitches, two of them covered.',
     '15 Tran Thai Tong, Cau Giay District', 'Hanoi', 21.030000, 105.790000, 'Asia/Ho_Chi_Minh', 1, @now, @now),
    ('5eed0000-0000-4000-8020-000000000010', @lan, 'SportMate Dong Da Badminton Center',
     'Three standard courts and a VIP court with better lighting and seating.',
     '60 Thai Ha, Dong Da District', 'Hanoi', 21.011000, 105.820000, 'Asia/Ho_Chi_Minh', 1, @now, @now),
    ('5eed0000-0000-4000-8020-000000000011', @lan, 'SportMate Long Bien Tennis Club',
     'Two hard courts across the river from the Old Quarter, coaching for beginners.',
     '25 Nguyen Van Cu, Long Bien District', 'Hanoi', 21.045000, 105.877000, 'Asia/Ho_Chi_Minh', 1, @now, @now),
    ('5eed0000-0000-4000-8020-000000000012', @minh, 'SportMate Hai Ba Trung Multi-sport',
     'Sports hall with a basketball court, a volleyball court and a table tennis corner.',
     '120 Minh Khai, Hai Ba Trung District', 'Hanoi', 20.996000, 105.858000, 'Asia/Ho_Chi_Minh', 1, @now, @now),
    ('5eed0000-0000-4000-8020-000000000013', @lan, 'SportMate Son Tra Pickleball',
     'Three pickleball courts and a tennis court a few minutes from the beach.',
     '40 Vo Nguyen Giap, Son Tra District', 'Da Nang', 16.070000, 108.245000, 'Asia/Ho_Chi_Minh', 1, @now, @now)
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
-- Court units. Sports are the ones seeded by the migrations, looked up by slug; a missing or inactive
-- sport resolves to NULL and fails the insert. Prices are VND per hour.
-- -----------------------------------------------------------------------------------------------------
INSERT INTO court_units (id, court_id, name, sport_id, price_per_hour, currency, is_active, created_at_utc, updated_at_utc)
VALUES
    ('5eed0000-0000-4000-8021-000000000101', '5eed0000-0000-4000-8020-000000000001', 'Court 1', (SELECT id FROM sports WHERE slug = 'badminton' AND is_active = 1), 100000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000000102', '5eed0000-0000-4000-8020-000000000001', 'Court 2', (SELECT id FROM sports WHERE slug = 'badminton' AND is_active = 1), 100000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000000103', '5eed0000-0000-4000-8020-000000000001', 'Court 3', (SELECT id FROM sports WHERE slug = 'badminton' AND is_active = 1), 100000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000000104', '5eed0000-0000-4000-8020-000000000001', 'Court 4', (SELECT id FROM sports WHERE slug = 'badminton' AND is_active = 1), 120000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000000201', '5eed0000-0000-4000-8020-000000000002', 'Pitch 1', (SELECT id FROM sports WHERE slug = 'football' AND is_active = 1), 320000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000000202', '5eed0000-0000-4000-8020-000000000002', 'Pitch 2', (SELECT id FROM sports WHERE slug = 'football' AND is_active = 1), 320000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000000301', '5eed0000-0000-4000-8020-000000000003', 'Court A', (SELECT id FROM sports WHERE slug = 'tennis' AND is_active = 1), 170000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000000302', '5eed0000-0000-4000-8020-000000000003', 'Court B', (SELECT id FROM sports WHERE slug = 'tennis' AND is_active = 1), 170000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000000401', '5eed0000-0000-4000-8020-000000000004', 'Pickleball 1', (SELECT id FROM sports WHERE slug = 'pickleball' AND is_active = 1), 120000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000000402', '5eed0000-0000-4000-8020-000000000004', 'Pickleball 2', (SELECT id FROM sports WHERE slug = 'pickleball' AND is_active = 1), 120000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000000403', '5eed0000-0000-4000-8020-000000000004', 'Pickleball 3', (SELECT id FROM sports WHERE slug = 'pickleball' AND is_active = 1), 120000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000000404', '5eed0000-0000-4000-8020-000000000004', 'Pickleball 4', (SELECT id FROM sports WHERE slug = 'pickleball' AND is_active = 1), 140000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000000501', '5eed0000-0000-4000-8020-000000000005', 'Full Court', (SELECT id FROM sports WHERE slug = 'basketball' AND is_active = 1), 200000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000000502', '5eed0000-0000-4000-8020-000000000005', 'Half Court', (SELECT id FROM sports WHERE slug = 'basketball' AND is_active = 1), 120000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000000601', '5eed0000-0000-4000-8020-000000000006', 'Table 1', (SELECT id FROM sports WHERE slug = 'table-tennis' AND is_active = 1), 60000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000000602', '5eed0000-0000-4000-8020-000000000006', 'Table 2', (SELECT id FROM sports WHERE slug = 'table-tennis' AND is_active = 1), 60000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000000603', '5eed0000-0000-4000-8020-000000000006', 'Table 3', (SELECT id FROM sports WHERE slug = 'table-tennis' AND is_active = 1), 60000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000000604', '5eed0000-0000-4000-8020-000000000006', 'Table 4', (SELECT id FROM sports WHERE slug = 'table-tennis' AND is_active = 1), 70000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000000701', '5eed0000-0000-4000-8020-000000000007', 'Tennis Court', (SELECT id FROM sports WHERE slug = 'tennis' AND is_active = 1), 180000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000000702', '5eed0000-0000-4000-8020-000000000007', 'Pickleball Court', (SELECT id FROM sports WHERE slug = 'pickleball' AND is_active = 1), 140000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000000703', '5eed0000-0000-4000-8020-000000000007', 'Badminton Court', (SELECT id FROM sports WHERE slug = 'badminton' AND is_active = 1), 110000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000000801', '5eed0000-0000-4000-8020-000000000008', 'Volleyball Court', (SELECT id FROM sports WHERE slug = 'volleyball' AND is_active = 1), 160000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000000802', '5eed0000-0000-4000-8020-000000000008', 'Badminton Court', (SELECT id FROM sports WHERE slug = 'badminton' AND is_active = 1), 100000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000000901', '5eed0000-0000-4000-8020-000000000009', 'Pitch A', (SELECT id FROM sports WHERE slug = 'football' AND is_active = 1), 300000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000000902', '5eed0000-0000-4000-8020-000000000009', 'Pitch B', (SELECT id FROM sports WHERE slug = 'football' AND is_active = 1), 300000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000000903', '5eed0000-0000-4000-8020-000000000009', 'Pitch C', (SELECT id FROM sports WHERE slug = 'football' AND is_active = 1), 350000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000001001', '5eed0000-0000-4000-8020-000000000010', 'Court 1', (SELECT id FROM sports WHERE slug = 'badminton' AND is_active = 1), 95000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000001002', '5eed0000-0000-4000-8020-000000000010', 'Court 2', (SELECT id FROM sports WHERE slug = 'badminton' AND is_active = 1), 95000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000001003', '5eed0000-0000-4000-8020-000000000010', 'Court 3', (SELECT id FROM sports WHERE slug = 'badminton' AND is_active = 1), 95000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000001004', '5eed0000-0000-4000-8020-000000000010', 'VIP Court', (SELECT id FROM sports WHERE slug = 'badminton' AND is_active = 1), 140000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000001101', '5eed0000-0000-4000-8020-000000000011', 'Court 1', (SELECT id FROM sports WHERE slug = 'tennis' AND is_active = 1), 160000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000001102', '5eed0000-0000-4000-8020-000000000011', 'Court 2', (SELECT id FROM sports WHERE slug = 'tennis' AND is_active = 1), 160000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000001201', '5eed0000-0000-4000-8020-000000000012', 'Basketball Court', (SELECT id FROM sports WHERE slug = 'basketball' AND is_active = 1), 190000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000001202', '5eed0000-0000-4000-8020-000000000012', 'Volleyball Court', (SELECT id FROM sports WHERE slug = 'volleyball' AND is_active = 1), 150000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000001203', '5eed0000-0000-4000-8020-000000000012', 'Table 1', (SELECT id FROM sports WHERE slug = 'table-tennis' AND is_active = 1), 60000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000001301', '5eed0000-0000-4000-8020-000000000013', 'Pickleball 1', (SELECT id FROM sports WHERE slug = 'pickleball' AND is_active = 1), 110000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000001302', '5eed0000-0000-4000-8020-000000000013', 'Pickleball 2', (SELECT id FROM sports WHERE slug = 'pickleball' AND is_active = 1), 110000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000001303', '5eed0000-0000-4000-8020-000000000013', 'Pickleball 3', (SELECT id FROM sports WHERE slug = 'pickleball' AND is_active = 1), 110000.00, 'VND', 1, @now, @now),
    ('5eed0000-0000-4000-8021-000000001304', '5eed0000-0000-4000-8020-000000000013', 'Tennis Court', (SELECT id FROM sports WHERE slug = 'tennis' AND is_active = 1), 150000.00, 'VND', 1, @now, @now)
ON DUPLICATE KEY UPDATE
    price_per_hour = VALUES(price_per_hour),
    currency = VALUES(currency),
    is_active = VALUES(is_active),
    updated_at_utc = @now;

-- -----------------------------------------------------------------------------------------------------
-- Opening hours, the same every day (0 = Sunday ... 6 = Saturday), court-local time. Extra periods
-- added to these venues are removed first, so the schedules below are exactly what they end up with.
-- -----------------------------------------------------------------------------------------------------
DELETE FROM court_operating_hours
WHERE court_id LIKE '5eed0000-0000-4000-8020-%'
  AND id NOT LIKE '5eed0000-0000-4000-8022-%';

INSERT INTO court_operating_hours (id, court_id, day_of_week, opens_at, closes_at, created_at_utc, updated_at_utc)
VALUES
    ('5eed0000-0000-4000-8022-000000000100', '5eed0000-0000-4000-8020-000000000001', 0, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000101', '5eed0000-0000-4000-8020-000000000001', 1, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000102', '5eed0000-0000-4000-8020-000000000001', 2, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000103', '5eed0000-0000-4000-8020-000000000001', 3, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000104', '5eed0000-0000-4000-8020-000000000001', 4, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000105', '5eed0000-0000-4000-8020-000000000001', 5, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000106', '5eed0000-0000-4000-8020-000000000001', 6, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000200', '5eed0000-0000-4000-8020-000000000002', 0, '06:00:00', '23:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000201', '5eed0000-0000-4000-8020-000000000002', 1, '06:00:00', '23:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000202', '5eed0000-0000-4000-8020-000000000002', 2, '06:00:00', '23:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000203', '5eed0000-0000-4000-8020-000000000002', 3, '06:00:00', '23:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000204', '5eed0000-0000-4000-8020-000000000002', 4, '06:00:00', '23:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000205', '5eed0000-0000-4000-8020-000000000002', 5, '06:00:00', '23:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000206', '5eed0000-0000-4000-8020-000000000002', 6, '06:00:00', '23:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000300', '5eed0000-0000-4000-8020-000000000003', 0, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000301', '5eed0000-0000-4000-8020-000000000003', 1, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000302', '5eed0000-0000-4000-8020-000000000003', 2, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000303', '5eed0000-0000-4000-8020-000000000003', 3, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000304', '5eed0000-0000-4000-8020-000000000003', 4, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000305', '5eed0000-0000-4000-8020-000000000003', 5, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000306', '5eed0000-0000-4000-8020-000000000003', 6, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000400', '5eed0000-0000-4000-8020-000000000004', 0, '05:30:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000401', '5eed0000-0000-4000-8020-000000000004', 1, '05:30:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000402', '5eed0000-0000-4000-8020-000000000004', 2, '05:30:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000403', '5eed0000-0000-4000-8020-000000000004', 3, '05:30:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000404', '5eed0000-0000-4000-8020-000000000004', 4, '05:30:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000405', '5eed0000-0000-4000-8020-000000000004', 5, '05:30:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000406', '5eed0000-0000-4000-8020-000000000004', 6, '05:30:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000500', '5eed0000-0000-4000-8020-000000000005', 0, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000501', '5eed0000-0000-4000-8020-000000000005', 1, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000502', '5eed0000-0000-4000-8020-000000000005', 2, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000503', '5eed0000-0000-4000-8020-000000000005', 3, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000504', '5eed0000-0000-4000-8020-000000000005', 4, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000505', '5eed0000-0000-4000-8020-000000000005', 5, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000506', '5eed0000-0000-4000-8020-000000000005', 6, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000600', '5eed0000-0000-4000-8020-000000000006', 0, '07:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000601', '5eed0000-0000-4000-8020-000000000006', 1, '07:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000602', '5eed0000-0000-4000-8020-000000000006', 2, '07:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000603', '5eed0000-0000-4000-8020-000000000006', 3, '07:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000604', '5eed0000-0000-4000-8020-000000000006', 4, '07:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000605', '5eed0000-0000-4000-8020-000000000006', 5, '07:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000606', '5eed0000-0000-4000-8020-000000000006', 6, '07:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000700', '5eed0000-0000-4000-8020-000000000007', 0, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000701', '5eed0000-0000-4000-8020-000000000007', 1, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000702', '5eed0000-0000-4000-8020-000000000007', 2, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000703', '5eed0000-0000-4000-8020-000000000007', 3, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000704', '5eed0000-0000-4000-8020-000000000007', 4, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000705', '5eed0000-0000-4000-8020-000000000007', 5, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000706', '5eed0000-0000-4000-8020-000000000007', 6, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000800', '5eed0000-0000-4000-8020-000000000008', 0, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000801', '5eed0000-0000-4000-8020-000000000008', 1, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000802', '5eed0000-0000-4000-8020-000000000008', 2, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000803', '5eed0000-0000-4000-8020-000000000008', 3, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000804', '5eed0000-0000-4000-8020-000000000008', 4, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000805', '5eed0000-0000-4000-8020-000000000008', 5, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000806', '5eed0000-0000-4000-8020-000000000008', 6, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000900', '5eed0000-0000-4000-8020-000000000009', 0, '06:00:00', '23:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000901', '5eed0000-0000-4000-8020-000000000009', 1, '06:00:00', '23:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000902', '5eed0000-0000-4000-8020-000000000009', 2, '06:00:00', '23:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000903', '5eed0000-0000-4000-8020-000000000009', 3, '06:00:00', '23:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000904', '5eed0000-0000-4000-8020-000000000009', 4, '06:00:00', '23:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000905', '5eed0000-0000-4000-8020-000000000009', 5, '06:00:00', '23:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000000906', '5eed0000-0000-4000-8020-000000000009', 6, '06:00:00', '23:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000001000', '5eed0000-0000-4000-8020-000000000010', 0, '05:30:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000001001', '5eed0000-0000-4000-8020-000000000010', 1, '05:30:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000001002', '5eed0000-0000-4000-8020-000000000010', 2, '05:30:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000001003', '5eed0000-0000-4000-8020-000000000010', 3, '05:30:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000001004', '5eed0000-0000-4000-8020-000000000010', 4, '05:30:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000001005', '5eed0000-0000-4000-8020-000000000010', 5, '05:30:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000001006', '5eed0000-0000-4000-8020-000000000010', 6, '05:30:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000001100', '5eed0000-0000-4000-8020-000000000011', 0, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000001101', '5eed0000-0000-4000-8020-000000000011', 1, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000001102', '5eed0000-0000-4000-8020-000000000011', 2, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000001103', '5eed0000-0000-4000-8020-000000000011', 3, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000001104', '5eed0000-0000-4000-8020-000000000011', 4, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000001105', '5eed0000-0000-4000-8020-000000000011', 5, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000001106', '5eed0000-0000-4000-8020-000000000011', 6, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000001200', '5eed0000-0000-4000-8020-000000000012', 0, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000001201', '5eed0000-0000-4000-8020-000000000012', 1, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000001202', '5eed0000-0000-4000-8020-000000000012', 2, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000001203', '5eed0000-0000-4000-8020-000000000012', 3, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000001204', '5eed0000-0000-4000-8020-000000000012', 4, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000001205', '5eed0000-0000-4000-8020-000000000012', 5, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000001206', '5eed0000-0000-4000-8020-000000000012', 6, '06:00:00', '22:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000001300', '5eed0000-0000-4000-8020-000000000013', 0, '05:30:00', '21:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000001301', '5eed0000-0000-4000-8020-000000000013', 1, '05:30:00', '21:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000001302', '5eed0000-0000-4000-8020-000000000013', 2, '05:30:00', '21:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000001303', '5eed0000-0000-4000-8020-000000000013', 3, '05:30:00', '21:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000001304', '5eed0000-0000-4000-8020-000000000013', 4, '05:30:00', '21:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000001305', '5eed0000-0000-4000-8020-000000000013', 5, '05:30:00', '21:00:00', @now, @now),
    ('5eed0000-0000-4000-8022-000000001306', '5eed0000-0000-4000-8020-000000000013', 6, '05:30:00', '21:00:00', @now, @now)
ON DUPLICATE KEY UPDATE
    opens_at = VALUES(opens_at),
    closes_at = VALUES(closes_at),
    updated_at_utc = @now;

-- -----------------------------------------------------------------------------------------------------
-- Photos of the new venues (court_unit_id NULL) and of their court units. kind 1 = image. The venue's
-- photo with sort_order 0 is its cover.
-- -----------------------------------------------------------------------------------------------------
INSERT INTO court_media (id, court_id, court_unit_id, kind, storage_key, external_url, caption, credit, sort_order, created_at_utc)
VALUES
    ('5eed0000-0000-4000-8023-000000000005', '5eed0000-0000-4000-8020-000000000001', NULL, 1, NULL, 'https://images.pexels.com/photos/8007094/pexels-photo-8007094.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Rubber court surface', 'Pexels (pexels.com/photo/8007094)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000006', '5eed0000-0000-4000-8020-000000000001', NULL, 1, NULL, 'https://images.pexels.com/photos/41000054/pexels-photo-41000054.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Indoor hall with blue courts', 'Pexels (pexels.com/photo/41000054)', 1, @now),
    ('5eed0000-0000-4000-8023-000000000007', '5eed0000-0000-4000-8020-000000000001', NULL, 1, NULL, 'https://images.pexels.com/photos/35300321/pexels-photo-35300321.jpeg?auto=compress&cs=tinysrgb&w=1280', 'The hall under the lights', 'Pexels (pexels.com/photo/35300321)', 2, @now),
    ('5eed0000-0000-4000-8023-000000000010', '5eed0000-0000-4000-8020-000000000002', NULL, 1, NULL, 'https://images.pexels.com/photos/16826135/pexels-photo-16826135.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Goal and floodlight', 'Pexels (pexels.com/photo/16826135)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000011', '5eed0000-0000-4000-8020-000000000002', NULL, 1, NULL, 'https://images.pexels.com/photos/30314817/pexels-photo-30314817.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Match on artificial turf', 'Pexels (pexels.com/photo/30314817)', 1, @now),
    ('5eed0000-0000-4000-8023-000000000012', '5eed0000-0000-4000-8020-000000000002', NULL, 1, NULL, 'https://images.pexels.com/photos/1378425/pexels-photo-1378425.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Floodlit artificial pitch', 'Pexels (pexels.com/photo/1378425)', 2, @now),
    ('5eed0000-0000-4000-8023-000000000015', '5eed0000-0000-4000-8020-000000000003', NULL, 1, NULL, 'https://images.pexels.com/photos/2435292/pexels-photo-2435292.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Centre court with stands', 'Pexels (pexels.com/photo/2435292)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000016', '5eed0000-0000-4000-8020-000000000003', NULL, 1, NULL, 'https://images.pexels.com/photos/1784798/pexels-photo-1784798.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Two floodlit courts', 'Pexels (pexels.com/photo/1784798)', 1, @now),
    ('5eed0000-0000-4000-8023-000000000017', '5eed0000-0000-4000-8020-000000000003', NULL, 1, NULL, 'https://images.pexels.com/photos/2815207/pexels-photo-2815207.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Courts in the city', 'Pexels (pexels.com/photo/2815207)', 2, @now),
    ('5eed0000-0000-4000-8023-000000000022', '5eed0000-0000-4000-8020-000000000004', NULL, 1, NULL, 'https://images.pexels.com/photos/29820786/pexels-photo-29820786.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Court and net', 'Pexels (pexels.com/photo/29820786)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000023', '5eed0000-0000-4000-8020-000000000004', NULL, 1, NULL, 'https://images.pexels.com/photos/37143606/pexels-photo-37143606.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Outdoor courts from above', 'Pexels (pexels.com/photo/37143606)', 1, @now),
    ('5eed0000-0000-4000-8023-000000000024', '5eed0000-0000-4000-8020-000000000004', NULL, 1, NULL, 'https://images.pexels.com/photos/17945162/pexels-photo-17945162.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Court lines from above', 'Pexels (pexels.com/photo/17945162)', 2, @now),
    ('5eed0000-0000-4000-8023-000000000027', '5eed0000-0000-4000-8020-000000000005', NULL, 1, NULL, 'https://images.pexels.com/photos/9276888/pexels-photo-9276888.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Multi-sport court from above', 'Pexels (pexels.com/photo/9276888)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000028', '5eed0000-0000-4000-8020-000000000005', NULL, 1, NULL, 'https://images.pexels.com/photos/33465077/pexels-photo-33465077.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Outdoor court', 'Pexels (pexels.com/photo/33465077)', 1, @now),
    ('5eed0000-0000-4000-8023-000000000029', '5eed0000-0000-4000-8020-000000000005', NULL, 1, NULL, 'https://images.pexels.com/photos/12155099/pexels-photo-12155099.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Full court', 'Pexels (pexels.com/photo/12155099)', 2, @now),
    ('5eed0000-0000-4000-8023-000000000034', '5eed0000-0000-4000-8020-000000000006', NULL, 1, NULL, 'https://images.pexels.com/photos/40213154/pexels-photo-40213154.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Bats and ball', 'Pexels (pexels.com/photo/40213154)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000035', '5eed0000-0000-4000-8020-000000000006', NULL, 1, NULL, 'https://images.pexels.com/photos/976873/pexels-photo-976873.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Bat and ball close up', 'Pexels (pexels.com/photo/976873)', 1, @now),
    ('5eed0000-0000-4000-8023-000000000036', '5eed0000-0000-4000-8020-000000000006', NULL, 1, NULL, 'https://images.pexels.com/photos/709134/pexels-photo-709134.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Table in the playing room', 'Pexels (pexels.com/photo/709134)', 2, @now),
    ('5eed0000-0000-4000-8023-000000000040', '5eed0000-0000-4000-8020-000000000007', NULL, 1, NULL, 'https://images.pexels.com/photos/31128424/pexels-photo-31128424.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Clay court', 'Pexels (pexels.com/photo/31128424)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000041', '5eed0000-0000-4000-8020-000000000007', NULL, 1, NULL, 'https://images.pexels.com/photos/29820786/pexels-photo-29820786.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Court and net', 'Pexels (pexels.com/photo/29820786)', 1, @now),
    ('5eed0000-0000-4000-8023-000000000042', '5eed0000-0000-4000-8020-000000000007', NULL, 1, NULL, 'https://images.pexels.com/photos/3660204/pexels-photo-3660204.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Court surface and rackets', 'Pexels (pexels.com/photo/3660204)', 2, @now),
    ('5eed0000-0000-4000-8023-000000000045', '5eed0000-0000-4000-8020-000000000008', NULL, 1, NULL, 'https://images.pexels.com/photos/30307746/pexels-photo-30307746.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Hall floor', 'Pexels (pexels.com/photo/30307746)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000046', '5eed0000-0000-4000-8020-000000000008', NULL, 1, NULL, 'https://images.pexels.com/photos/41000054/pexels-photo-41000054.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Indoor hall with blue courts', 'Pexels (pexels.com/photo/41000054)', 1, @now),
    ('5eed0000-0000-4000-8023-000000000047', '5eed0000-0000-4000-8020-000000000008', NULL, 1, NULL, 'https://images.pexels.com/photos/32681156/pexels-photo-32681156.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Indoor court during a game', 'Pexels (pexels.com/photo/32681156)', 2, @now),
    ('5eed0000-0000-4000-8023-000000000051', '5eed0000-0000-4000-8020-000000000009', NULL, 1, NULL, 'https://images.pexels.com/photos/1378425/pexels-photo-1378425.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Floodlit artificial pitch', 'Pexels (pexels.com/photo/1378425)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000052', '5eed0000-0000-4000-8020-000000000009', NULL, 1, NULL, 'https://images.pexels.com/photos/13907456/pexels-photo-13907456.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Five-a-side pitch at night', 'Pexels (pexels.com/photo/13907456)', 1, @now),
    ('5eed0000-0000-4000-8023-000000000053', '5eed0000-0000-4000-8020-000000000009', NULL, 1, NULL, 'https://images.pexels.com/photos/16826135/pexels-photo-16826135.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Goal and floodlight', 'Pexels (pexels.com/photo/16826135)', 2, @now),
    ('5eed0000-0000-4000-8023-000000000058', '5eed0000-0000-4000-8020-000000000010', NULL, 1, NULL, 'https://images.pexels.com/photos/41000054/pexels-photo-41000054.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Indoor hall with blue courts', 'Pexels (pexels.com/photo/41000054)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000059', '5eed0000-0000-4000-8020-000000000010', NULL, 1, NULL, 'https://images.pexels.com/photos/35300321/pexels-photo-35300321.jpeg?auto=compress&cs=tinysrgb&w=1280', 'The hall under the lights', 'Pexels (pexels.com/photo/35300321)', 1, @now),
    ('5eed0000-0000-4000-8023-000000000060', '5eed0000-0000-4000-8020-000000000010', NULL, 1, NULL, 'https://images.pexels.com/photos/14392174/pexels-photo-14392174.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Umpire chair and net', 'Pexels (pexels.com/photo/14392174)', 2, @now),
    ('5eed0000-0000-4000-8023-000000000063', '5eed0000-0000-4000-8020-000000000011', NULL, 1, NULL, 'https://images.pexels.com/photos/9739475/pexels-photo-9739475.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Courts from the air', 'Pexels (pexels.com/photo/9739475)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000064', '5eed0000-0000-4000-8020-000000000011', NULL, 1, NULL, 'https://images.pexels.com/photos/2435292/pexels-photo-2435292.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Centre court with stands', 'Pexels (pexels.com/photo/2435292)', 1, @now),
    ('5eed0000-0000-4000-8023-000000000065', '5eed0000-0000-4000-8020-000000000011', NULL, 1, NULL, 'https://images.pexels.com/photos/1784798/pexels-photo-1784798.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Two floodlit courts', 'Pexels (pexels.com/photo/1784798)', 2, @now),
    ('5eed0000-0000-4000-8023-000000000069', '5eed0000-0000-4000-8020-000000000012', NULL, 1, NULL, 'https://images.pexels.com/photos/33465077/pexels-photo-33465077.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Outdoor court', 'Pexels (pexels.com/photo/33465077)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000070', '5eed0000-0000-4000-8020-000000000012', NULL, 1, NULL, 'https://images.pexels.com/photos/30307746/pexels-photo-30307746.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Hall floor', 'Pexels (pexels.com/photo/30307746)', 1, @now),
    ('5eed0000-0000-4000-8023-000000000071', '5eed0000-0000-4000-8020-000000000012', NULL, 1, NULL, 'https://images.pexels.com/photos/976873/pexels-photo-976873.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Bat and ball close up', 'Pexels (pexels.com/photo/976873)', 2, @now),
    ('5eed0000-0000-4000-8023-000000000076', '5eed0000-0000-4000-8020-000000000013', NULL, 1, NULL, 'https://images.pexels.com/photos/29820786/pexels-photo-29820786.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Court and net', 'Pexels (pexels.com/photo/29820786)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000077', '5eed0000-0000-4000-8020-000000000013', NULL, 1, NULL, 'https://images.pexels.com/photos/30760348/pexels-photo-30760348.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Blue hard courts', 'Pexels (pexels.com/photo/30760348)', 1, @now),
    ('5eed0000-0000-4000-8023-000000000078', '5eed0000-0000-4000-8020-000000000013', NULL, 1, NULL, 'https://images.pexels.com/photos/37143606/pexels-photo-37143606.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Outdoor courts from above', 'Pexels (pexels.com/photo/37143606)', 2, @now),
    ('5eed0000-0000-4000-8023-000000000001', '5eed0000-0000-4000-8020-000000000001', '5eed0000-0000-4000-8021-000000000101', 1, NULL, 'https://images.pexels.com/photos/41000054/pexels-photo-41000054.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Court 1: indoor hall with blue courts', 'Pexels (pexels.com/photo/41000054)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000002', '5eed0000-0000-4000-8020-000000000001', '5eed0000-0000-4000-8021-000000000102', 1, NULL, 'https://images.pexels.com/photos/35300321/pexels-photo-35300321.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Court 2: the hall under the lights', 'Pexels (pexels.com/photo/35300321)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000003', '5eed0000-0000-4000-8020-000000000001', '5eed0000-0000-4000-8021-000000000103', 1, NULL, 'https://images.pexels.com/photos/14392174/pexels-photo-14392174.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Court 3: umpire chair and net', 'Pexels (pexels.com/photo/14392174)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000004', '5eed0000-0000-4000-8020-000000000001', '5eed0000-0000-4000-8021-000000000104', 1, NULL, 'https://images.pexels.com/photos/3660204/pexels-photo-3660204.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Court 4: court surface and rackets', 'Pexels (pexels.com/photo/3660204)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000008', '5eed0000-0000-4000-8020-000000000002', '5eed0000-0000-4000-8021-000000000201', 1, NULL, 'https://images.pexels.com/photos/1378425/pexels-photo-1378425.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Pitch 1: floodlit artificial pitch', 'Pexels (pexels.com/photo/1378425)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000009', '5eed0000-0000-4000-8020-000000000002', '5eed0000-0000-4000-8021-000000000202', 1, NULL, 'https://images.pexels.com/photos/13907456/pexels-photo-13907456.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Pitch 2: five-a-side pitch at night', 'Pexels (pexels.com/photo/13907456)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000013', '5eed0000-0000-4000-8020-000000000003', '5eed0000-0000-4000-8021-000000000301', 1, NULL, 'https://images.pexels.com/photos/13425628/pexels-photo-13425628.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Court A: hard courts from above', 'Pexels (pexels.com/photo/13425628)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000014', '5eed0000-0000-4000-8020-000000000003', '5eed0000-0000-4000-8021-000000000302', 1, NULL, 'https://images.pexels.com/photos/9739475/pexels-photo-9739475.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Court B: courts from the air', 'Pexels (pexels.com/photo/9739475)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000018', '5eed0000-0000-4000-8020-000000000004', '5eed0000-0000-4000-8021-000000000401', 1, NULL, 'https://images.pexels.com/photos/29820786/pexels-photo-29820786.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Pickleball 1: court and net', 'Pexels (pexels.com/photo/29820786)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000019', '5eed0000-0000-4000-8020-000000000004', '5eed0000-0000-4000-8021-000000000402', 1, NULL, 'https://images.pexels.com/photos/37143606/pexels-photo-37143606.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Pickleball 2: outdoor courts from above', 'Pexels (pexels.com/photo/37143606)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000020', '5eed0000-0000-4000-8020-000000000004', '5eed0000-0000-4000-8021-000000000403', 1, NULL, 'https://images.pexels.com/photos/17945162/pexels-photo-17945162.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Pickleball 3: court lines from above', 'Pexels (pexels.com/photo/17945162)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000021', '5eed0000-0000-4000-8020-000000000004', '5eed0000-0000-4000-8021-000000000404', 1, NULL, 'https://images.pexels.com/photos/32975182/pexels-photo-32975182.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Pickleball 4: indoor court', 'Pexels (pexels.com/photo/32975182)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000025', '5eed0000-0000-4000-8020-000000000005', '5eed0000-0000-4000-8021-000000000501', 1, NULL, 'https://images.pexels.com/photos/33465077/pexels-photo-33465077.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Full Court: outdoor court', 'Pexels (pexels.com/photo/33465077)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000026', '5eed0000-0000-4000-8020-000000000005', '5eed0000-0000-4000-8021-000000000502', 1, NULL, 'https://images.pexels.com/photos/12155099/pexels-photo-12155099.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Half Court: full court', 'Pexels (pexels.com/photo/12155099)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000030', '5eed0000-0000-4000-8020-000000000006', '5eed0000-0000-4000-8021-000000000601', 1, NULL, 'https://images.pexels.com/photos/709134/pexels-photo-709134.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Table 1: table in the playing room', 'Pexels (pexels.com/photo/709134)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000031', '5eed0000-0000-4000-8020-000000000006', '5eed0000-0000-4000-8021-000000000602', 1, NULL, 'https://images.pexels.com/photos/40213154/pexels-photo-40213154.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Table 2: bats and ball', 'Pexels (pexels.com/photo/40213154)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000032', '5eed0000-0000-4000-8020-000000000006', '5eed0000-0000-4000-8021-000000000603', 1, NULL, 'https://images.pexels.com/photos/976873/pexels-photo-976873.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Table 3: bat and ball close up', 'Pexels (pexels.com/photo/976873)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000033', '5eed0000-0000-4000-8020-000000000006', '5eed0000-0000-4000-8021-000000000604', 1, NULL, 'https://images.pexels.com/photos/709134/pexels-photo-709134.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Table 4: table in the playing room', 'Pexels (pexels.com/photo/709134)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000037', '5eed0000-0000-4000-8020-000000000007', '5eed0000-0000-4000-8021-000000000701', 1, NULL, 'https://images.pexels.com/photos/30760348/pexels-photo-30760348.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Tennis Court: blue hard courts', 'Pexels (pexels.com/photo/30760348)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000038', '5eed0000-0000-4000-8020-000000000007', '5eed0000-0000-4000-8021-000000000702', 1, NULL, 'https://images.pexels.com/photos/32975182/pexels-photo-32975182.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Pickleball Court: indoor court', 'Pexels (pexels.com/photo/32975182)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000039', '5eed0000-0000-4000-8020-000000000007', '5eed0000-0000-4000-8021-000000000703', 1, NULL, 'https://images.pexels.com/photos/14392174/pexels-photo-14392174.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Badminton Court: umpire chair and net', 'Pexels (pexels.com/photo/14392174)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000043', '5eed0000-0000-4000-8020-000000000008', '5eed0000-0000-4000-8021-000000000801', 1, NULL, 'https://images.pexels.com/photos/32602955/pexels-photo-32602955.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Volleyball Court: indoor court', 'Pexels (pexels.com/photo/32602955)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000044', '5eed0000-0000-4000-8020-000000000008', '5eed0000-0000-4000-8021-000000000802', 1, NULL, 'https://images.pexels.com/photos/8007094/pexels-photo-8007094.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Badminton Court: rubber court surface', 'Pexels (pexels.com/photo/8007094)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000048', '5eed0000-0000-4000-8020-000000000009', '5eed0000-0000-4000-8021-000000000901', 1, NULL, 'https://images.pexels.com/photos/13907456/pexels-photo-13907456.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Pitch A: five-a-side pitch at night', 'Pexels (pexels.com/photo/13907456)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000049', '5eed0000-0000-4000-8020-000000000009', '5eed0000-0000-4000-8021-000000000902', 1, NULL, 'https://images.pexels.com/photos/16826135/pexels-photo-16826135.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Pitch B: goal and floodlight', 'Pexels (pexels.com/photo/16826135)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000050', '5eed0000-0000-4000-8020-000000000009', '5eed0000-0000-4000-8021-000000000903', 1, NULL, 'https://images.pexels.com/photos/30314817/pexels-photo-30314817.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Pitch C: match on artificial turf', 'Pexels (pexels.com/photo/30314817)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000054', '5eed0000-0000-4000-8020-000000000010', '5eed0000-0000-4000-8021-000000001001', 1, NULL, 'https://images.pexels.com/photos/35300321/pexels-photo-35300321.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Court 1: the hall under the lights', 'Pexels (pexels.com/photo/35300321)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000055', '5eed0000-0000-4000-8020-000000000010', '5eed0000-0000-4000-8021-000000001002', 1, NULL, 'https://images.pexels.com/photos/14392174/pexels-photo-14392174.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Court 2: umpire chair and net', 'Pexels (pexels.com/photo/14392174)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000056', '5eed0000-0000-4000-8020-000000000010', '5eed0000-0000-4000-8021-000000001003', 1, NULL, 'https://images.pexels.com/photos/3660204/pexels-photo-3660204.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Court 3: court surface and rackets', 'Pexels (pexels.com/photo/3660204)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000057', '5eed0000-0000-4000-8020-000000000010', '5eed0000-0000-4000-8021-000000001004', 1, NULL, 'https://images.pexels.com/photos/8007094/pexels-photo-8007094.jpeg?auto=compress&cs=tinysrgb&w=1280', 'VIP Court: rubber court surface', 'Pexels (pexels.com/photo/8007094)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000061', '5eed0000-0000-4000-8020-000000000011', '5eed0000-0000-4000-8021-000000001101', 1, NULL, 'https://images.pexels.com/photos/31379978/pexels-photo-31379978.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Court 1: courts among the trees', 'Pexels (pexels.com/photo/31379978)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000062', '5eed0000-0000-4000-8020-000000000011', '5eed0000-0000-4000-8021-000000001102', 1, NULL, 'https://images.pexels.com/photos/13425628/pexels-photo-13425628.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Court 2: hard courts from above', 'Pexels (pexels.com/photo/13425628)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000066', '5eed0000-0000-4000-8020-000000000012', '5eed0000-0000-4000-8021-000000001201', 1, NULL, 'https://images.pexels.com/photos/9276888/pexels-photo-9276888.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Basketball Court: multi-sport court from above', 'Pexels (pexels.com/photo/9276888)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000067', '5eed0000-0000-4000-8020-000000000012', '5eed0000-0000-4000-8021-000000001202', 1, NULL, 'https://images.pexels.com/photos/32602955/pexels-photo-32602955.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Volleyball Court: indoor court', 'Pexels (pexels.com/photo/32602955)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000068', '5eed0000-0000-4000-8020-000000000012', '5eed0000-0000-4000-8021-000000001203', 1, NULL, 'https://images.pexels.com/photos/40213154/pexels-photo-40213154.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Table 1: bats and ball', 'Pexels (pexels.com/photo/40213154)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000072', '5eed0000-0000-4000-8020-000000000013', '5eed0000-0000-4000-8021-000000001301', 1, NULL, 'https://images.pexels.com/photos/37143606/pexels-photo-37143606.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Pickleball 1: outdoor courts from above', 'Pexels (pexels.com/photo/37143606)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000073', '5eed0000-0000-4000-8020-000000000013', '5eed0000-0000-4000-8021-000000001302', 1, NULL, 'https://images.pexels.com/photos/17945162/pexels-photo-17945162.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Pickleball 2: court lines from above', 'Pexels (pexels.com/photo/17945162)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000074', '5eed0000-0000-4000-8020-000000000013', '5eed0000-0000-4000-8021-000000001303', 1, NULL, 'https://images.pexels.com/photos/32975182/pexels-photo-32975182.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Pickleball 3: indoor court', 'Pexels (pexels.com/photo/32975182)', 0, @now),
    ('5eed0000-0000-4000-8023-000000000075', '5eed0000-0000-4000-8020-000000000013', '5eed0000-0000-4000-8021-000000001304', 1, NULL, 'https://images.pexels.com/photos/2815207/pexels-photo-2815207.jpeg?auto=compress&cs=tinysrgb&w=1280', 'Tennis Court: courts in the city', 'Pexels (pexels.com/photo/2815207)', 0, @now)
ON DUPLICATE KEY UPDATE
    external_url = VALUES(external_url),
    caption = VALUES(caption),
    credit = VALUES(credit),
    sort_order = VALUES(sort_order);

-- -----------------------------------------------------------------------------------------------------
-- Photos of the venues of dev-sample-data.sql and dev-court-discovery.sql. Each row is only inserted when
-- its venue or court unit exists.
-- -----------------------------------------------------------------------------------------------------
INSERT INTO court_media (id, court_id, court_unit_id, kind, storage_key, external_url, caption, credit, sort_order, created_at_utc)
SELECT * FROM (
    SELECT '5eed0000-0000-4000-8023-000000000079' AS id, '5eed0000-0000-4000-8012-000000000001' AS court_id, CAST(NULL AS CHAR(36)) AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/30314817/pexels-photo-30314817.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Match on artificial turf' AS caption, 'Pexels (pexels.com/photo/30314817)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM courts WHERE id = '5eed0000-0000-4000-8012-000000000001'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000080' AS id, '5eed0000-0000-4000-8012-000000000001' AS court_id, CAST(NULL AS CHAR(36)) AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/12155099/pexels-photo-12155099.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Full court' AS caption, 'Pexels (pexels.com/photo/12155099)' AS credit, 1 AS sort_order, @now AS created_at_utc FROM courts WHERE id = '5eed0000-0000-4000-8012-000000000001'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000081' AS id, '5eed0000-0000-4000-8012-000000000001' AS court_id, '5eed0000-0000-4000-8013-000000000001' AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/1378425/pexels-photo-1378425.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Floodlit artificial pitch' AS caption, 'Pexels (pexels.com/photo/1378425)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM court_units WHERE id = '5eed0000-0000-4000-8013-000000000001'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000082' AS id, '5eed0000-0000-4000-8012-000000000001' AS court_id, '5eed0000-0000-4000-8013-000000000011' AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/13907456/pexels-photo-13907456.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Five-a-side pitch at night' AS caption, 'Pexels (pexels.com/photo/13907456)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM court_units WHERE id = '5eed0000-0000-4000-8013-000000000011'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000083' AS id, '5eed0000-0000-4000-8012-000000000001' AS court_id, '5eed0000-0000-4000-8013-000000000002' AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/9276888/pexels-photo-9276888.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Multi-sport court from above' AS caption, 'Pexels (pexels.com/photo/9276888)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM court_units WHERE id = '5eed0000-0000-4000-8013-000000000002'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000084' AS id, '5eed0000-0000-4000-8012-000000000001' AS court_id, '5eed0000-0000-4000-8013-000000000003' AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/32681156/pexels-photo-32681156.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Indoor court during a game' AS caption, 'Pexels (pexels.com/photo/32681156)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM court_units WHERE id = '5eed0000-0000-4000-8013-000000000003'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000085' AS id, '5eed0000-0000-4000-8012-000000000002' AS court_id, CAST(NULL AS CHAR(36)) AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/17945162/pexels-photo-17945162.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Court lines from above' AS caption, 'Pexels (pexels.com/photo/17945162)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM courts WHERE id = '5eed0000-0000-4000-8012-000000000002'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000086' AS id, '5eed0000-0000-4000-8012-000000000002' AS court_id, CAST(NULL AS CHAR(36)) AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/31128424/pexels-photo-31128424.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Clay court' AS caption, 'Pexels (pexels.com/photo/31128424)' AS credit, 1 AS sort_order, @now AS created_at_utc FROM courts WHERE id = '5eed0000-0000-4000-8012-000000000002'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000087' AS id, '5eed0000-0000-4000-8012-000000000002' AS court_id, '5eed0000-0000-4000-8013-000000000004' AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/32975182/pexels-photo-32975182.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Indoor court' AS caption, 'Pexels (pexels.com/photo/32975182)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM court_units WHERE id = '5eed0000-0000-4000-8013-000000000004'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000088' AS id, '5eed0000-0000-4000-8012-000000000002' AS court_id, '5eed0000-0000-4000-8013-000000000012' AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/29820786/pexels-photo-29820786.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Court and net' AS caption, 'Pexels (pexels.com/photo/29820786)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM court_units WHERE id = '5eed0000-0000-4000-8013-000000000012'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000089' AS id, '5eed0000-0000-4000-8012-000000000002' AS court_id, '5eed0000-0000-4000-8013-000000000013' AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/37143606/pexels-photo-37143606.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Outdoor courts from above' AS caption, 'Pexels (pexels.com/photo/37143606)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM court_units WHERE id = '5eed0000-0000-4000-8013-000000000013'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000090' AS id, '5eed0000-0000-4000-8012-000000000002' AS court_id, '5eed0000-0000-4000-8013-000000000005' AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/31379978/pexels-photo-31379978.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Courts among the trees' AS caption, 'Pexels (pexels.com/photo/31379978)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM court_units WHERE id = '5eed0000-0000-4000-8013-000000000005'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000091' AS id, '5eed0000-0000-4000-8012-000000000003' AS court_id, CAST(NULL AS CHAR(36)) AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/3660204/pexels-photo-3660204.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Court surface and rackets' AS caption, 'Pexels (pexels.com/photo/3660204)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM courts WHERE id = '5eed0000-0000-4000-8012-000000000003'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000092' AS id, '5eed0000-0000-4000-8012-000000000003' AS court_id, CAST(NULL AS CHAR(36)) AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/709134/pexels-photo-709134.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Table in the playing room' AS caption, 'Pexels (pexels.com/photo/709134)' AS credit, 1 AS sort_order, @now AS created_at_utc FROM courts WHERE id = '5eed0000-0000-4000-8012-000000000003'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000093' AS id, '5eed0000-0000-4000-8012-000000000003' AS court_id, '5eed0000-0000-4000-8013-000000000006' AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/8007094/pexels-photo-8007094.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Rubber court surface' AS caption, 'Pexels (pexels.com/photo/8007094)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM court_units WHERE id = '5eed0000-0000-4000-8013-000000000006'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000094' AS id, '5eed0000-0000-4000-8012-000000000003' AS court_id, '5eed0000-0000-4000-8013-000000000014' AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/41000054/pexels-photo-41000054.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Indoor hall with blue courts' AS caption, 'Pexels (pexels.com/photo/41000054)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM court_units WHERE id = '5eed0000-0000-4000-8013-000000000014'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000095' AS id, '5eed0000-0000-4000-8012-000000000003' AS court_id, '5eed0000-0000-4000-8013-000000000015' AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/35300321/pexels-photo-35300321.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'The hall under the lights' AS caption, 'Pexels (pexels.com/photo/35300321)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM court_units WHERE id = '5eed0000-0000-4000-8013-000000000015'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000096' AS id, '5eed0000-0000-4000-8012-000000000003' AS court_id, '5eed0000-0000-4000-8013-000000000016' AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/14392174/pexels-photo-14392174.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Umpire chair and net' AS caption, 'Pexels (pexels.com/photo/14392174)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM court_units WHERE id = '5eed0000-0000-4000-8013-000000000016'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000097' AS id, '5eed0000-0000-4000-8012-000000000003' AS court_id, '5eed0000-0000-4000-8013-000000000007' AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/40213154/pexels-photo-40213154.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Bats and ball' AS caption, 'Pexels (pexels.com/photo/40213154)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM court_units WHERE id = '5eed0000-0000-4000-8013-000000000007'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000098' AS id, '5eed0000-0000-4000-8012-000000000003' AS court_id, '5eed0000-0000-4000-8013-000000000017' AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/976873/pexels-photo-976873.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Bat and ball close up' AS caption, 'Pexels (pexels.com/photo/976873)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM court_units WHERE id = '5eed0000-0000-4000-8013-000000000017'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000099' AS id, '5eed0000-0000-4000-8012-000000000004' AS court_id, CAST(NULL AS CHAR(36)) AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/13425628/pexels-photo-13425628.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Hard courts from above' AS caption, 'Pexels (pexels.com/photo/13425628)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM courts WHERE id = '5eed0000-0000-4000-8012-000000000004'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000100' AS id, '5eed0000-0000-4000-8012-000000000004' AS court_id, CAST(NULL AS CHAR(36)) AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/9739475/pexels-photo-9739475.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Courts from the air' AS caption, 'Pexels (pexels.com/photo/9739475)' AS credit, 1 AS sort_order, @now AS created_at_utc FROM courts WHERE id = '5eed0000-0000-4000-8012-000000000004'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000101' AS id, '5eed0000-0000-4000-8012-000000000004' AS court_id, '5eed0000-0000-4000-8013-000000000008' AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/2435292/pexels-photo-2435292.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Centre court with stands' AS caption, 'Pexels (pexels.com/photo/2435292)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM court_units WHERE id = '5eed0000-0000-4000-8013-000000000008'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000102' AS id, '5eed0000-0000-4000-8012-000000000004' AS court_id, '5eed0000-0000-4000-8013-000000000018' AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/1784798/pexels-photo-1784798.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Two floodlit courts' AS caption, 'Pexels (pexels.com/photo/1784798)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM court_units WHERE id = '5eed0000-0000-4000-8013-000000000018'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000103' AS id, '5eed0000-0000-4000-8012-000000000005' AS court_id, CAST(NULL AS CHAR(36)) AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/32602955/pexels-photo-32602955.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Indoor court' AS caption, 'Pexels (pexels.com/photo/32602955)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM courts WHERE id = '5eed0000-0000-4000-8012-000000000005'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000104' AS id, '5eed0000-0000-4000-8012-000000000005' AS court_id, '5eed0000-0000-4000-8013-000000000009' AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/30307746/pexels-photo-30307746.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Hall floor' AS caption, 'Pexels (pexels.com/photo/30307746)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM court_units WHERE id = '5eed0000-0000-4000-8013-000000000009'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000105' AS id, '5eed0000-0000-4000-8012-000000000005' AS court_id, '5eed0000-0000-4000-8013-000000000019' AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/32681156/pexels-photo-32681156.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Indoor court during a game' AS caption, 'Pexels (pexels.com/photo/32681156)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM court_units WHERE id = '5eed0000-0000-4000-8013-000000000019'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000106' AS id, '5eed0000-0000-4000-8000-000000000001' AS court_id, CAST(NULL AS CHAR(36)) AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/2815207/pexels-photo-2815207.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Courts in the city' AS caption, 'Pexels (pexels.com/photo/2815207)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM courts WHERE id = '5eed0000-0000-4000-8000-000000000001'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000107' AS id, '5eed0000-0000-4000-8000-000000000001' AS court_id, CAST(NULL AS CHAR(36)) AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/17945162/pexels-photo-17945162.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Court lines from above' AS caption, 'Pexels (pexels.com/photo/17945162)' AS credit, 1 AS sort_order, @now AS created_at_utc FROM courts WHERE id = '5eed0000-0000-4000-8000-000000000001'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000108' AS id, '5eed0000-0000-4000-8000-000000000001' AS court_id, '5eed0000-0000-4000-8001-000000000001' AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/30760348/pexels-photo-30760348.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Blue hard courts' AS caption, 'Pexels (pexels.com/photo/30760348)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM court_units WHERE id = '5eed0000-0000-4000-8001-000000000001'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000109' AS id, '5eed0000-0000-4000-8000-000000000001' AS court_id, '5eed0000-0000-4000-8001-000000000002' AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/32975182/pexels-photo-32975182.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Indoor court' AS caption, 'Pexels (pexels.com/photo/32975182)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM court_units WHERE id = '5eed0000-0000-4000-8001-000000000002'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000110' AS id, '5eed0000-0000-4000-8000-000000000002' AS court_id, CAST(NULL AS CHAR(36)) AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/3660204/pexels-photo-3660204.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Court surface and rackets' AS caption, 'Pexels (pexels.com/photo/3660204)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM courts WHERE id = '5eed0000-0000-4000-8000-000000000002'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000111' AS id, '5eed0000-0000-4000-8000-000000000002' AS court_id, CAST(NULL AS CHAR(36)) AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/33465077/pexels-photo-33465077.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Outdoor court' AS caption, 'Pexels (pexels.com/photo/33465077)' AS credit, 1 AS sort_order, @now AS created_at_utc FROM courts WHERE id = '5eed0000-0000-4000-8000-000000000002'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000112' AS id, '5eed0000-0000-4000-8000-000000000002' AS court_id, '5eed0000-0000-4000-8001-000000000003' AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/8007094/pexels-photo-8007094.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Rubber court surface' AS caption, 'Pexels (pexels.com/photo/8007094)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM court_units WHERE id = '5eed0000-0000-4000-8001-000000000003'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000113' AS id, '5eed0000-0000-4000-8000-000000000002' AS court_id, '5eed0000-0000-4000-8001-000000000004' AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/709134/pexels-photo-709134.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Table in the playing room' AS caption, 'Pexels (pexels.com/photo/709134)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM court_units WHERE id = '5eed0000-0000-4000-8001-000000000004'
    UNION ALL SELECT '5eed0000-0000-4000-8023-000000000114' AS id, '5eed0000-0000-4000-8000-000000000002' AS court_id, '5eed0000-0000-4000-8001-000000000005' AS court_unit_id, 1 AS kind, CAST(NULL AS CHAR(64)) AS storage_key, 'https://images.pexels.com/photos/12155099/pexels-photo-12155099.jpeg?auto=compress&cs=tinysrgb&w=1280' AS external_url, 'Full court' AS caption, 'Pexels (pexels.com/photo/12155099)' AS credit, 0 AS sort_order, @now AS created_at_utc FROM court_units WHERE id = '5eed0000-0000-4000-8001-000000000005'
) AS seed
ON DUPLICATE KEY UPDATE
    external_url = VALUES(external_url),
    caption = VALUES(caption),
    credit = VALUES(credit),
    sort_order = VALUES(sort_order);

COMMIT;

-- Venues with their number of court units, opening periods and photos.
SELECT c.name,
       c.city,
       (SELECT COUNT(*) FROM court_units cu WHERE cu.court_id = c.id) AS court_units,
       (SELECT COUNT(*) FROM court_operating_hours h WHERE h.court_id = c.id) AS periods,
       (SELECT COUNT(*) FROM court_media m WHERE m.court_id = c.id) AS photos
FROM courts c
WHERE c.id IN (SELECT DISTINCT court_id FROM court_media WHERE id LIKE '5eed0000-0000-4000-8023-%')
ORDER BY c.city, c.name;
