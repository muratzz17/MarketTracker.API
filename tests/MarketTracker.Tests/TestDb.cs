using MarketTracker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MarketTracker.Tests;

// Testler için bellek içi (InMemory) veritabanı.
// Her test kendi adıyla AYRI bir veritabanı alır → testler birbirini etkilemez.
// (Gerçek PostgreSQL kurmadan servisleri test etmenin hızlı yolu.)
public static class TestDb
{
    public static AppDbContext Create() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
}
