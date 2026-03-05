create table events(
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    name VARCHAR(255) NOT NULL,
    venue VARCHAR(255) NOT NULL,
    event_date TIMESTAMPTZ NOT NULL,
    total_tickets INT NOT NULL,
    available_tickets INT NOT NULL,
    price DECIMAL(10, 2) NOT NULL,
    created_at TIMESTAMPTZ DEFAULT NOW()
);

create table tickets(
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    event_id UUID NOT NULL REFERENCES events(id),
    user_email VARCHAR(255) NOT NULL,
    -- 0 = pending | 1 = confirmed | 2 = cancelled
    status  SMALLINT NOT NULL DEFAULT 0,
    reserved_at TIMESTAMPTZ DEFAULT NOW(),
    confirmed_at TIMESTAMPTZ
);

CREATE INDEX idx_events_event_id ON tickets(event_id);
CREATE INDEX idx_tickets_status ON tickets(status);

INSERT INTO events (name, venue, event_date, total_tickets, available_tickets, price)
VALUES 
    ('Show do Coldplay', 'Allianz Parque', '2026-06-15 21:00:00+00', 1000, 1000, 350.00),
    ('Rock in Rio', 'Cidade do Rock', '2026-09-20 18:00:00+00', 5000, 5000, 250.00);