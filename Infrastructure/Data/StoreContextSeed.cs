using System;
using System.Reflection;
using System.Text.Json;
using Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

namespace Infrastructure.Data;

public class StoreContextSeed
{

  public static async Task SeedAsync(StoreContext context, UserManager<AppUser> userManager)
    {
        var adminEmail = "admin@test.com";
        var user = await userManager.Users.FirstOrDefaultAsync(x => x.UserName == adminEmail);

        if (user == null)
        {
            user = new AppUser
            {
                UserName = adminEmail,
                Email = adminEmail
            };

            var createResult = await userManager.CreateAsync(user, "Pa$$w0rd");
            if (createResult.Succeeded)
            {
                await userManager.AddToRoleAsync(user, "Admin");
            }
        }
        else if (!await userManager.IsInRoleAsync(user, "Admin"))
        {
            await userManager.AddToRoleAsync(user, "Admin");
        }

        

        var path = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

        if (!context.Products.Any())
        {
            // Remonte d'un niveau depuis le dossier d'exécution pour trouver le fichier JSON
            var productsData = await File.ReadAllTextAsync(Path.Combine(path!,"Data/SeedData/products.json"));

            var products = JsonSerializer.Deserialize<List<Product>>(productsData);

            if (products == null) return;

            context.Products.AddRange(products);

            await context.SaveChangesAsync();
        }


        // Corrige les produits déjà en base dont PictureUrl pointe encore vers placeimg.com
        var brokenProducts = await context.Products
            .Where(p => p.PictureUrl != null && p.PictureUrl.Contains("placeimg.com"))
            .ToListAsync();

        if (brokenProducts.Count > 0)
        {
            foreach (var product in brokenProducts)
            {
                product.PictureUrl = "/images/products/placeholder.png";
            }

            await context.SaveChangesAsync();
        }


        if (!context.DeliveryMethods.Any())
        {
            var deliveryData = await File.ReadAllTextAsync(Path.Combine(path!,"Data/SeedData/delivery.json"));
            var methods = JsonSerializer.Deserialize<List<DeliveryMethod>>(deliveryData);

            if (methods is null) return;

            context.DeliveryMethods.AddRange(methods);
            await context.SaveChangesAsync();
        }
    }

}
