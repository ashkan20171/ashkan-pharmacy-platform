using Ashkan.Pharmacy.Infrastructure; using Microsoft.AspNetCore.Mvc; using Microsoft.EntityFrameworkCore;
namespace Ashkan.Pharmacy.Api.Controllers;
[ApiController][Route("api/categories")] public sealed class CategoriesController(PharmacyDbContext db):ControllerBase{[HttpGet]public async Task<IActionResult> List()=>Ok(await db.Categories.AsNoTracking().Where(x=>x.IsActive).OrderBy(x=>x.Name).Select(x=>new{id=x.Id,x.Name,x.Slug,x.Description}).ToListAsync());}
