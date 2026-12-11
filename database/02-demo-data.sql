USE leave_desk;
START TRANSACTION;

-- Fictional classroom data. Run against a fresh database.
INSERT IGNORE INTO departments (id, name) VALUES (1, 'Operations'), (2, 'People and Culture'), (3, 'Engineering');
INSERT IGNORE INTO employees (id, department_id, name, email, position, hired_on, role, password_hash) VALUES
 (1, 2, 'Mira Santos', 'manager@leavedesk.test', 'People Operations Manager', '2022-06-13', 'Manager',
  'AQAAAAIAAYagAAAAELrtRbPiKY1Z+FTSMRfNVQSEwODUalwQQohIZtNz4zr53+Ux0Y7UR1iRAUsYQmUs4g=='),
 (2, 1, 'Ana Cruz', 'employee@leavedesk.test', 'Operations Associate', '2024-08-12', 'Employee',
  'AQAAAAIAAYagAAAAEJcaCYjpCKKKZLr46ihCXCyHgHnplbsc8OlwDYSqLQGzlQHHokwqxsbQDe/7fGkFbw=='),
 (3, 3, 'Joel Tan', 'staff@leavedesk.test', 'Support Analyst', '2025-02-17', 'Employee',
  'AQAAAAIAAYagAAAAEKwrCs4Fmp0RqzHc8h1uPJ541pe0s3QuCjWsB1fdP0mOpgzeqpSR0MRgQCUyK5RbVg==');
INSERT IGNORE INTO leave_types (id, name, default_days) VALUES (1, 'Vacation leave', 10), (2, 'Sick leave', 8);
INSERT IGNORE INTO leave_balances (employee_id, leave_type_id, remaining_days) VALUES
 (1,1,10),(1,2,8),(2,1,8),(2,2,8),(3,1,10),(3,2,8);
INSERT IGNORE INTO leave_requests
 (id, employee_id, leave_type_id, start_date, end_date, requested_days, reason, status, created_at, reviewed_by, reviewed_at, review_note)
 VALUES
 (1, 2, 1, '2026-11-19', '2026-11-20', 2, 'Family reunion.', 'Approved', '2026-11-13 09:00:00', 1, '2026-11-14 10:00:00', 'Coverage confirmed.'),
 (2, 2, 1, '2026-12-07', '2026-12-07', 1, 'Personal appointment.', 'Pending', '2026-11-28 09:00:00', NULL, NULL, NULL);
INSERT IGNORE INTO overtime_requests
 (id, employee_id, start_date, duration_minutes, reason, status, created_at, reviewed_by, reviewed_at, review_note)
 VALUES
 (1, 2, '2026-11-24', 90, 'Close the inventory report.', 'Rejected', '2026-11-23 09:00:00', 1, '2026-11-24 10:00:00', 'The report was rescheduled.'),
 (2, 3, '2026-12-08', 120, 'Support the scheduled deployment.', 'Pending', '2026-11-29 09:00:00', NULL, NULL, NULL);
INSERT IGNORE INTO undertime_requests (id, employee_id, start_date, requested_time, reason, created_at)
 VALUES (1, 2, '2026-12-09', '15:00:00', 'Attend an appointment.', '2026-11-29 10:00:00');

COMMIT;
