using AMCS.Infrastructure.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AMCS.Infrastructure.Data;

public static class DataSeeder
{
    private const int CustomerCount = 1_000_000;
    private const int ContractorCount = 100_000;
    private const int BatchSize = 10_000;

    private static readonly string[] FirstNames =
    [
        "James", "Mary", "John", "Patricia", "Robert", "Jennifer", "Michael", "Linda",
        "William", "Elizabeth", "David", "Barbara", "Richard", "Susan", "Joseph", "Jessica",
        "Thomas", "Sarah", "Charles", "Karen", "Christopher", "Lisa", "Daniel", "Nancy",
        "Matthew", "Betty", "Anthony", "Margaret", "Mark", "Sandra", "Donald", "Ashley",
        "Steven", "Kimberly", "Paul", "Emily", "Andrew", "Donna", "Joshua", "Michelle",
        "Kenneth", "Dorothy", "Kevin", "Carol", "Brian", "Amanda", "George", "Melissa",
        "Timothy", "Deborah", "Ronald", "Stephanie", "Edward", "Rebecca", "Jason", "Sharon",
        "Jeffrey", "Laura", "Ryan", "Cynthia", "Jacob", "Kathleen", "Gary", "Amy",
        "Nicholas", "Angela", "Eric", "Shirley", "Jonathan", "Anna", "Stephen", "Brenda",
        "Frank", "Diane", "Raymond", "Alice", "Gregory", "Julie", "Jack", "Helen"
    ];

    private static readonly string[] LastNames =
    [
        "Smith", "Johnson", "Williams", "Brown", "Jones", "Garcia", "Miller", "Davis",
        "Rodriguez", "Martinez", "Hernandez", "Lopez", "Gonzalez", "Wilson", "Anderson", "Thomas",
        "Taylor", "Moore", "Jackson", "Martin", "Lee", "Perez", "Thompson", "White",
        "Harris", "Sanchez", "Clark", "Ramirez", "Lewis", "Robinson", "Walker", "Young",
        "Allen", "King", "Wright", "Scott", "Torres", "Nguyen", "Hill", "Flores",
        "Green", "Adams", "Nelson", "Baker", "Hall", "Rivera", "Campbell", "Mitchell",
        "Carter", "Roberts", "Phillips", "Evans", "Turner", "Parker", "Edwards", "Collins",
        "Stewart", "Morris", "Murphy", "Cook", "Rogers", "Morgan", "Peterson", "Cooper",
        "Reed", "Bailey", "Bell", "Gomez", "Kelly", "Howard", "Ward", "Cox",
        "Diaz", "Richardson", "Wood", "Watson", "Brooks", "Bennett", "Gray", "James",
        "Reyes", "Price", "West", "Burns", "Gordon", "Shaw", "Holmes", "Fowler"
    ];

    private static readonly string[] BusinessPrefixes =
    [
        "Premier", "Elite", "Quality", "Pro", "First", "Apex", "Summit", "Prime",
        "Superior", "Preferred", "Trusted", "Reliable", "Swift", "Quick", "Best", "Top",
        "Alpha", "Metro", "Pacific", "National", "United", "Central", "Royal", "Golden",
        "Premium", "Select", "Advance", "Master", "Expert", "Progressive", "Dynamic", "Sterling",
        "Crown", "Global", "Regional", "Local", "Premiere", "Signature", "Ultimate", "Peak",
        "Vertex", "Nexus", "Pinnacle", "Zenith", "Atlas", "Titan", "Phoenix"
    ];

    private static readonly string[] BusinessTypes =
    [
        "Construction", "Electrical", "Plumbing", "Roofing", "Landscaping", "HVAC",
        "Painting", "Carpentry", "Flooring", "Cleaning", "Moving", "Handyman",
        "Pest Control", "Appliance Repair", "Window", "Fencing", "Concrete", "Masonry",
        "Remodeling", "Drywall", "Insulation", "Demolition", "Excavation", "Paving",
        "Siding", "Gutter", "Foundation", "Deck", "Garage", "Basement", "Kitchen",
        "Bathroom", "Roof", "Solar", "Generator", "Security", "Fire Sprinkler",
        "Elevator", "Crane", "Scaffolding", "Welding", "Ironwork", "Glass"
    ];

    public static async Task SeedAsync(MarketplaceDbContext db, CancellationToken ct = default)
    {
        if (await db.Customers.AnyAsync(ct))
            return;

        // Use seed for reproducible random data; change for different randomization
        var rand = new Random(42);

        Guid? firstCustomerId = null;

        // Seed customers in batches; each gets distinct FirstName + LastName
        for (var offset = 0; offset < CustomerCount; offset += BatchSize)
        {
            var batch = Math.Min(BatchSize, CustomerCount - offset);
            var customers = new List<Customer>(batch);
            for (var i = 0; i < batch; i++)
            {
                var idx = offset + i;
                var first = FirstNames[idx % FirstNames.Length];
                var last = LastNames[(idx / FirstNames.Length) % LastNames.Length];
                var suffix = (idx >= FirstNames.Length * LastNames.Length)
                    ? $"-{idx}"
                    : "";
                customers.Add(new Customer
                {
                    Id = Guid.NewGuid(),
                    FirstName = first,
                    LastName = last + suffix
                });
            }
            if (offset == 0)
                firstCustomerId = customers[0].Id;
            db.Customers.AddRange(customers);
            await db.SaveChangesAsync(ct);
        }

        // Seed contractors in batches; each gets distinct name (Prefix + Type + #N)
        for (var offset = 0; offset < ContractorCount; offset += BatchSize)
        {
            var batch = Math.Min(BatchSize, ContractorCount - offset);
            var contractors = new List<Contractor>(batch);
            for (var i = 0; i < batch; i++)
            {
                var idx = offset + i;
                var prefix = BusinessPrefixes[idx % BusinessPrefixes.Length];
                var type = BusinessTypes[(idx / BusinessPrefixes.Length) % BusinessTypes.Length];
                var suffix = (idx >= BusinessPrefixes.Length * BusinessTypes.Length)
                    ? $" #{idx}"
                    : "";
                contractors.Add(new Contractor
                {
                    Id = Guid.NewGuid(),
                    Name = $"{prefix} {type}{suffix}",
                    Rating = Math.Round((decimal)(3.0 + rand.NextDouble() * 2.0), 1)
                });
            }
            db.Contractors.AddRange(contractors);
            await db.SaveChangesAsync(ct);
        }

        // One sample job (links to first customer)
        var job = new Job
        {
            Id = Guid.NewGuid(),
            StartDate = DateTime.UtcNow.AddDays(7),
            DueDate = DateTime.UtcNow.AddDays(14),
            Budget = 5000,
            Description = "Kitchen renovation - cabinets and countertops",
            CustomerId = firstCustomerId!.Value
        };
        db.Jobs.Add(job);
        await db.SaveChangesAsync(ct);
    }
}
