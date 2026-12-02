-- Domain'deki Product ve BaseEntity alanlarının PostgreSQL karşılığı.
CREATE TABLE IF NOT EXISTS products (
    id uuid PRIMARY KEY,
    name text NOT NULL,
    stock integer NOT NULL CHECK (stock >= 0),
    price bigint NOT NULL CHECK (price >= 0),
    created_date timestamp with time zone NOT NULL,
    updated_date timestamp with time zone NULL
);

-- Aynı kurulum tekrar çalıştırıldığında örnek ürünler çoğalmaz.
INSERT INTO products (id, name, stock, price, created_date) VALUES
    ('3d798a85-d28a-4b41-a95b-3bc94d6bc36d', 'Ürün 1', 10, 100, now()),
    ('e1a710df-6fb5-4325-b609-4e92b7361160', 'Ürün 2', 20, 250, now()),
    ('4e93140c-6ed0-422c-bcbf-ae1e0a1fcbb1', 'Ürün 3', 5, 500, now())
ON CONFLICT (id) DO NOTHING;
