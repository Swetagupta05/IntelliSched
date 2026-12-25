-- Seed Roles (003_SeedData.sql)
INSERT INTO dbo.Roles (Id, Name, Description)
SELECT 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1', 'Admin', 'Full administrative access'
WHERE NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Id = 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1');

INSERT INTO dbo.Roles (Id, Name, Description)
SELECT 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa2', 'Operator', 'Can manage jobs, resources, schedules, and executions'
WHERE NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Id = 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa2');

INSERT INTO dbo.Roles (Id, Name, Description)
SELECT 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa3', 'Viewer', 'Read-only access to schedules and analytics'
WHERE NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Id = 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa3');
