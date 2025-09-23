-- Create additional extensions if needed
CREATE EXTENSION IF NOT EXISTS "uuid-ossp";

-- Create the myadmin user if it doesn't exist
DO $$ BEGIN
    CREATE USER myadmin WITH PASSWORD 'StrongPasswordHere';
EXCEPTION
    WHEN duplicate_object THEN 
        ALTER USER myadmin PASSWORD 'StrongPasswordHere';
END $$;

-- Grant superuser privileges to myadmin
ALTER USER myadmin WITH SUPERUSER CREATEDB CREATEROLE;

-- Create fraud risk level enum
DO $$ BEGIN
    CREATE TYPE fraud_risk_level AS ENUM ('low', 'medium', 'high', 'critical');
EXCEPTION
    WHEN duplicate_object THEN null;
END $$;

-- Create fraud status enum  
DO $$ BEGIN
    CREATE TYPE fraud_status AS ENUM ('pending', 'approved', 'rejected', 'under_review');
EXCEPTION
    WHEN duplicate_object THEN null;
END $$;

-- Grant permissions to myadmin user
GRANT ALL PRIVILEGES ON DATABASE "FraudRuleEngineService" TO myadmin;