using ByteBoard.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ByteBoard.Data
{
    public static class SeedData
    {
        public static async Task InitializeAsync( IServiceProvider serviceProvider )
        {
            using var context = new ApplicationDbContext(
                serviceProvider.GetRequiredService<DbContextOptions<ApplicationDbContext>>());

            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            // -------------------- Already seeded? --------------------
            if (context.Boards.Any())
                return;

            // -------------------- Users --------------------
            var alice = new ApplicationUser
            {
                UserName = "alice@byteboard.dev",
                Email = "alice@byteboard.dev",
                EmailConfirmed = true
            };
            var bob = new ApplicationUser
            {
                UserName = "bob@byteboard.dev",
                Email = "bob@byteboard.dev",
                EmailConfirmed = true
            };

            await userManager.CreateAsync(alice, "Password1!");
            await userManager.CreateAsync(bob, "Password1!");

            // -------------------- Boards --------------------
            var generalBoard = new Board
            {
                BoardName = "General Discussion",
                BoardDescription = "A place to talk about anything and everything. No specific topic required.",
                CreatedAt = DateTimeOffset.UtcNow
            };

            var techBoard = new Board
            {
                BoardName = "Tech Talk",
                BoardDescription = "Discuss the latest in software, hardware, and all things technology.",
                CreatedAt = DateTimeOffset.UtcNow
            };

            context.Boards.AddRange(generalBoard, techBoard);
            await context.SaveChangesAsync();

            // -------------------- Threads --------------------
            var introThread = new BoardThread
            {
                ThreadName = "Introduce Yourself",
                ThreadDescription = "New here? Drop a quick intro so the community can get to know you!",
                BoardId = generalBoard.BoardId,
                ApplicationUserId = alice.Id,
                CreatedAt = DateTimeOffset.UtcNow
            };

            var csharpThread = new BoardThread
            {
                ThreadName = "C# Tips and Tricks",
                ThreadDescription = "Share your favourite C# patterns, shortcuts, and lessons learned the hard way.",
                BoardId = techBoard.BoardId,
                ApplicationUserId = bob.Id,
                CreatedAt = DateTimeOffset.UtcNow
            };

            context.Threads.AddRange(introThread, csharpThread);
            await context.SaveChangesAsync();

            // -------------------- Posts --------------------
            var aliceIntroPost = new Post
            {
                PostTitle = "Hey everyone, I'm Alice!",
                PostContent = "Hi all! I'm Alice, a full-stack developer based in Austin. " +
                              "I spend most of my time working with ASP.NET Core and React. " +
                              "Excited to be part of this community and share what I know!",
                ThreadId = introThread.ThreadId,
                ApplicationUserId = alice.Id,
                CreatedAt = DateTimeOffset.UtcNow
            };

            var bobIntroPost = new Post
            {
                PostTitle = "Bob checking in",
                PostContent = "What's up folks! I'm Bob, a backend engineer who lives and breathes C#. " +
                              "I've been writing .NET apps for about six years now. " +
                              "Looking forward to some good discussions here!",
                ThreadId = introThread.ThreadId,
                ApplicationUserId = bob.Id,
                CreatedAt = DateTimeOffset.UtcNow
            };

            var bobTechPost = new Post
            {
                PostTitle = "Always use DateTimeOffset instead of DateTime",
                PostContent = "One of the most common mistakes I see in .NET codebases is using DateTime " +
                              "for timestamps. The problem is that DateTime has no timezone context, which " +
                              "causes all sorts of bugs when your server and users are in different timezones. " +
                              "Switch to DateTimeOffset and store everything in UTC — your future self will thank you. " +
                              "This is especially important when working with SQL Server, which maps DateTimeOffset " +
                              "natively and preserves the offset information.",
                ThreadId = csharpThread.ThreadId,
                ApplicationUserId = bob.Id,
                CreatedAt = DateTimeOffset.UtcNow
            };

            context.Posts.AddRange(aliceIntroPost, bobIntroPost, bobTechPost);
            await context.SaveChangesAsync();

            // -------------------- Favorites --------------------
            // Alice favorites Bob's tech post
            alice.FavoritePosts.Add(bobTechPost);

            // Bob favorites the intro thread
            bob.FavoriteThreads.Add(introThread);

            await context.SaveChangesAsync();
        }
    }
}