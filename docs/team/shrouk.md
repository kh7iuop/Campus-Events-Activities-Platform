 **Role:** Database design and persistence

**Owned in this project**
- `docs/database/schema.sql`, `Models/Entities.cs`, `AppDbContext`, `DbSeeder`, and the EF Core migration
- The five tables (Roles, Users, Categories, Events, EventRegistrations) and their relationships, including the many-to-many between students and events
- Database-level rules: check constraints on event capacity and dates, unique indexes on email, role and category names, and the composite unique index that prevents registering the same student twice
- Seed data, and the connection-string setup for running the project on a new machine

**Explained in the discussion:** why statuses are stored as ints with C# enums, why `RemainingSeats` is computed instead of stored, and the difference between the EF migration and schema.sql..
