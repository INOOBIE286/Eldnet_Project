CREATE DATABASE IF NOT EXISTS leave_desk CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;
USE leave_desk;

CREATE TABLE IF NOT EXISTS departments (
    id INT PRIMARY KEY AUTO_INCREMENT,
    name VARCHAR(100) NOT NULL UNIQUE
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS employees (
    id INT PRIMARY KEY AUTO_INCREMENT,
    department_id INT NOT NULL,
    name VARCHAR(100) NOT NULL,
    email VARCHAR(254) NOT NULL UNIQUE,
    position VARCHAR(100) NOT NULL,
    hired_on DATE NOT NULL,
    role ENUM('Employee', 'Manager') NOT NULL DEFAULT 'Employee',
    active BOOLEAN NOT NULL DEFAULT TRUE,
    password_hash VARCHAR(256) NOT NULL,
    auth_version INT NOT NULL DEFAULT 1,
    FOREIGN KEY (department_id) REFERENCES departments(id)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS leave_types (
    id INT PRIMARY KEY AUTO_INCREMENT,
    name VARCHAR(100) NOT NULL UNIQUE,
    default_days INT NOT NULL CHECK (default_days BETWEEN 0 AND 365)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS leave_balances (
    employee_id INT NOT NULL,
    leave_type_id INT NOT NULL,
    remaining_days INT NOT NULL CHECK (remaining_days >= 0),
    PRIMARY KEY (employee_id, leave_type_id),
    FOREIGN KEY (employee_id) REFERENCES employees(id),
    FOREIGN KEY (leave_type_id) REFERENCES leave_types(id) ON DELETE CASCADE
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS leave_requests (
    id INT PRIMARY KEY AUTO_INCREMENT,
    employee_id INT NOT NULL,
    leave_type_id INT NOT NULL,
    start_date DATE NOT NULL,
    end_date DATE NOT NULL,
    requested_days INT NOT NULL CHECK (requested_days >= 1),
    reason VARCHAR(500) NOT NULL,
    status ENUM('Pending', 'Approved', 'Rejected') NOT NULL DEFAULT 'Pending',
    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    reviewed_by INT NULL,
    reviewed_at TIMESTAMP NULL,
    review_note VARCHAR(300) NULL,
    CHECK (end_date >= start_date),
    INDEX leave_owner_dates (employee_id, start_date, end_date),
    INDEX leave_queue (status, created_at),
    FOREIGN KEY (employee_id) REFERENCES employees(id),
    FOREIGN KEY (leave_type_id) REFERENCES leave_types(id),
    FOREIGN KEY (reviewed_by) REFERENCES employees(id)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS overtime_requests (
    id INT PRIMARY KEY AUTO_INCREMENT,
    employee_id INT NOT NULL,
    start_date DATE NOT NULL,
    duration_minutes INT NOT NULL CHECK (duration_minutes BETWEEN 1 AND 720),
    reason VARCHAR(500) NOT NULL,
    status ENUM('Pending', 'Approved', 'Rejected') NOT NULL DEFAULT 'Pending',
    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    reviewed_by INT NULL,
    reviewed_at TIMESTAMP NULL,
    review_note VARCHAR(300) NULL,
    INDEX overtime_queue (status, created_at),
    FOREIGN KEY (employee_id) REFERENCES employees(id),
    FOREIGN KEY (reviewed_by) REFERENCES employees(id)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS undertime_requests (
    id INT PRIMARY KEY AUTO_INCREMENT,
    employee_id INT NOT NULL,
    start_date DATE NOT NULL,
    requested_time TIME NOT NULL CHECK (requested_time >= '00:00:00' AND requested_time < '24:00:00'),
    reason VARCHAR(500) NOT NULL,
    status ENUM('Pending', 'Approved', 'Rejected') NOT NULL DEFAULT 'Pending',
    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    reviewed_by INT NULL,
    reviewed_at TIMESTAMP NULL,
    review_note VARCHAR(300) NULL,
    INDEX undertime_queue (status, created_at),
    FOREIGN KEY (employee_id) REFERENCES employees(id),
    FOREIGN KEY (reviewed_by) REFERENCES employees(id)
) ENGINE=InnoDB;

-- The view provides one history and review queue while each kind has its own constraints.
CREATE OR REPLACE SQL SECURITY INVOKER VIEW request_history AS
    SELECT 'Leave' AS kind, id, employee_id, start_date, end_date, leave_type_id,
           requested_days, NULL AS duration_minutes, NULL AS requested_time, reason,
           CAST(status AS CHAR) AS status, created_at, reviewed_by, reviewed_at, review_note
    FROM leave_requests
    UNION ALL
    SELECT 'Overtime', id, employee_id, start_date, NULL, NULL, NULL, duration_minutes, NULL,
           reason, CAST(status AS CHAR), created_at, reviewed_by, reviewed_at, review_note
    FROM overtime_requests
    UNION ALL
    SELECT 'Undertime', id, employee_id, start_date, NULL, NULL, NULL, NULL, requested_time,
           reason, CAST(status AS CHAR), created_at, reviewed_by, reviewed_at, review_note
    FROM undertime_requests;
