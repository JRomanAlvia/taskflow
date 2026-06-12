-- TaskFlow demo seed data. Source of truth: .agents/context/decisions.md ("Seeded demo data").
--
-- 9 users (user1 .. user9) all share the documented demo password "Demo123!"
-- (a deliberate, documented demo credential — see decisions.md and the README).
-- It is stored only as a BCrypt hash ($2b$, cost 12), generated and verified
-- against the plaintext before being embedded here.

INSERT INTO users (username, password_hash)
SELECT 'user' || n,
       '$2b$12$8JjzVmdstRLQhka.S2yRleQ6I/yu3DJuy8LDVJOmgg60pWMaZW8tu'
FROM generate_series(1, 9) AS n;

-- user1 is the primary demo account: 12 hand-written tasks with realistic
-- titles/descriptions, mixed statuses, and past / today / future / NULL due dates.
-- Due dates use now() arithmetic so the demo stays fresh whenever it is seeded.

INSERT INTO tasks (user_id, title, description, status, due_date)
SELECT u.id, t.title, t.description, t.status, t.due_date
FROM users u
CROSS JOIN (VALUES
    ('Finalize Q2 budget review',
     'Consolidate the team spreadsheets and send the summary to finance.',
     'Done',       now() - interval '5 days'),
    ('Prepare demo for stakeholder meeting',
     'Walk through registration, login, and the task board end to end.',
     'InProgress', now() + interval '3 hours'),
    ('Fix login redirect bug',
     'Users landing on a deep link are bounced to the home page after sign-in.',
     'InProgress', now() - interval '1 day'),
    ('Write unit tests for task service',
     'Cover validation failures and the ownership-scoping rules.',
     'Pending',    now() + interval '2 days'),
    ('Update onboarding documentation',
     'New-starter guide still references the old VPN setup.',
     'Pending',    NULL),
    ('Refactor notification module',
     'Split the email and in-app channels behind a single interface.',
     'InProgress', now() + interval '5 days'),
    ('Review security audit findings',
     'Triage the report, file issues for the two medium findings.',
     'Done',       now() - interval '10 days'),
    ('Plan team offsite agenda',
     'Collect topic proposals and book the venue for the afternoon session.',
     'Pending',    now() + interval '14 days'),
    ('Migrate CI pipeline to new runners',
     'Move the build and test stages off the deprecated shared runners.',
     'Done',       now() - interval '2 days'),
    ('Draft blog post on release highlights',
     NULL,
     'Pending',    NULL),
    ('Triage open customer issues',
     'Label and prioritise everything that came in over the weekend.',
     'InProgress', now()),
    ('Set up monitoring dashboards',
     'Latency and error-rate panels for the API, alerting at p95 > 500ms.',
     'Done',       NULL)
) AS t(title, description, status, due_date)
WHERE u.username = 'user1';

-- Remaining 38 tasks spread across user2 .. user9 (5 each for user2..user7,
-- 4 each for user8 and user9). Statuses rotate Pending/InProgress/Done and
-- due dates cycle through past, today-ish, future, and NULL via now() arithmetic.

WITH owners AS (
    SELECT id,
           username,
           row_number() OVER (ORDER BY username) AS un
    FROM users
    WHERE username <> 'user1'
),
slots AS (
    SELECT o.id AS user_id,
           ((o.un - 1) * 5 + g.n)::int AS k
    FROM owners o
    CROSS JOIN generate_series(1, 5) AS g(n)
    WHERE NOT (o.username IN ('user8', 'user9') AND g.n = 5)
)
INSERT INTO tasks (user_id, title, description, status, due_date)
SELECT
    s.user_id,
    (ARRAY[
        'Review pull request feedback',
        'Update API documentation',
        'Fix flaky integration test',
        'Prepare sprint retrospective notes',
        'Refactor logging configuration',
        'Investigate slow query on reports',
        'Renew TLS certificates',
        'Clean up unused feature flags',
        'Write onboarding checklist',
        'Audit third-party dependencies'
    ])[(s.k % 10) + 1],
    CASE s.k % 4
        WHEN 0 THEN NULL
        WHEN 1 THEN 'Carried over from last sprint; needs a final review.'
        WHEN 2 THEN 'Estimated at half a day; coordinate with the platform team.'
        ELSE        'Low priority, pick up when the main board is clear.'
    END,
    (ARRAY['Pending', 'InProgress', 'Done'])[(s.k % 3) + 1],
    CASE s.k % 5
        WHEN 0 THEN now() - make_interval(days => (s.k % 7) + 1)
        WHEN 1 THEN now() + interval '6 hours'
        WHEN 2 THEN now() + make_interval(days => (s.k % 10) + 2)
        WHEN 3 THEN NULL
        ELSE        now() + make_interval(days => (s.k % 14) + 7)
    END
FROM slots s;
