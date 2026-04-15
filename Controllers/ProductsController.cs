using DEMOEFCORE.ApplicationDatabase;
using DEMOEFCORE.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace DEMOEFCORE.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ProductsController(AppDbContext context)
        {
            _context = context;
        }

        // =========================================
        // 🚨 1. BULK INSERT (EF CORE PAIN vs SOLUTION)
        // =========================================

        [HttpPost("bulk-insert")]
        public async Task<IActionResult> BulkInsert()
        {
            var products = Enumerable.Range(1, 10000).Select(i => new Product
            {
                Name = $"Product {i}",
                Price = i,
                Stock = i
            }).ToList();

            /*
            ❌ EF CORE PAIN POINT:
            ----------------------------------------
            _context.Products.AddRange(products);
            await _context.SaveChangesAsync();

            - Tracks ALL 10,000 entities
            - Generates 10,000 INSERT statements OR batched tracking overhead
            - High memory usage
            - Slow execution
            */

            await _context.BulkInsertAsync(products);

            /*
            ✅ SOLUTION (Entity Framework Extensions):
            ----------------------------------------
            - No tracking
            - Optimized SQL batch insert
            - Minimal memory usage
            - Executes in milliseconds instead of seconds
            */

            return Ok("Bulk Insert Completed 🚀");
        }

        // =========================================
        // ⚡ 2. BULK UPDATE (TRACKING PROBLEM)
        // =========================================

        [HttpPut("bulk-update")]
        public async Task<IActionResult> BulkUpdate()
        {
            var products = await _context.Products.Take(5000).ToListAsync();

            products.ForEach(p => p.Price += 10);

            /*
            ❌ EF CORE PAIN POINT:
            ----------------------------------------
            foreach(var p in products)
            {
                _context.Products.Update(p);
            }
            await _context.SaveChangesAsync();

            - Requires loading data first
            - Entity tracking overhead
            - One-by-one update logic internally
            - Slow for large datasets
            */

            await _context.BulkUpdateAsync(products);

            /*
            ✅ SOLUTION:
            - Updates directly in optimized SQL batches
            - No per-entity tracking cost
            - Handles thousands of rows efficiently
            */

            return Ok("Bulk Update Completed ⚡");
        }

        // =========================================
        // ❌ 3. BULK DELETE (LOADING PROBLEM)
        // =========================================

        [HttpDelete("bulk-delete")]
        public async Task<IActionResult> BulkDelete()
        {
            var products = await _context.Products
                .Where(p => p.Stock < 100)
                .ToListAsync();

            /*
            ❌ EF CORE PAIN POINT:
            ----------------------------------------
            - Must load data into memory first
            - Then delete each entity
            - Waste of memory + time
            */

            await _context.BulkDeleteAsync(products);

            /*
            ✅ SOLUTION:
            - Deletes directly in SQL
            - No loading required
            - Extremely fast for large datasets
            */

            return Ok("Bulk Delete Completed ❌");
        }

        // =========================================
        // 🔥 4. BULK MERGE (NO UPSERT IN EF CORE)
        // =========================================

        [HttpPost("bulk-merge")]
        public async Task<IActionResult> BulkMerge()
        {
            var products = new List<Product>
        {
            new Product { Id = 1, Name = "Updated Product", Price = 999, Stock = 10 },
            new Product { Name = "New Product", Price = 200, Stock = 20 }
        };

            /*
            ❌ EF CORE PAIN POINT:
            ----------------------------------------
            - No built-in UPSERT support
            - Must manually:
                1. Check if exists
                2. Update or Insert
            - Leads to multiple DB calls
            - Complex and error-prone logic
            */

            await _context.BulkMergeAsync(products);

            /*
            ✅ SOLUTION:
            - Single operation handles INSERT + UPDATE
            - No duplicate queries
            - Clean and scalable
            */

            return Ok("Bulk Merge Completed 🔥");
        }

        // =========================================
        // ⚡ 5. DELETE WITHOUT LOADING (BIG WIN)
        // =========================================

        [HttpDelete("delete-direct")]
        public async Task<IActionResult> DeleteDirect()
        {
            /*
            ❌ EF CORE PAIN POINT:
            ----------------------------------------
            var items = _context.Products.Where(...).ToList();
            _context.RemoveRange(items);
            await _context.SaveChangesAsync();

            - Loads data unnecessarily
            - Memory overhead
            - Slow for large datasets
            */

            await _context.Products
                .Where(p => p.Price < 50)
                .DeleteFromQueryAsync();

            /*
            ✅ SOLUTION:
            - Direct SQL DELETE execution
            - No entity loading
            - Zero tracking overhead
            */

            return Ok("Direct Delete Completed ⚡");
        }

        // =========================================
        // ⚡ 6. UPDATE WITHOUT LOADING
        // =========================================

        [HttpPut("update-direct")]
        public async Task<IActionResult> UpdateDirect()
        {
            /*
            ❌ EF CORE PAIN POINT:
            ----------------------------------------
            - Must load entities first
            - Then modify + SaveChanges
            - Extra DB round trips
            */

            await _context.Products
                .Where(p => p.Stock < 10)
                .UpdateFromQueryAsync(p => new Product
                {
                    Price = p.Price + 20
                });

            /*
            ✅ SOLUTION:
            - Executes UPDATE directly in SQL
            - No tracking or loading
            - Massive performance gain
            */

            return Ok("Direct Update Completed ⚡");
        }

        // =========================================
        // 📊 7. BENCHMARK (VIRAL MOMENT)
        // =========================================

        [HttpGet("benchmark")]
        public async Task<IActionResult> Benchmark()
        {
            var products = Enumerable.Range(1, 5000).Select(i => new Product
            {
                Name = $"Test {i}",
                Price = i,
                Stock = i
            }).ToList();

            /*
            ❌ EF CORE BASELINE:
            - AddRange + SaveChanges
            - Tracking overhead
            - Slow bulk execution
            */

            var watch = Stopwatch.StartNew();

            _context.Products.AddRange(products);
            await _context.SaveChangesAsync();

            watch.Stop();
            var efTime = watch.ElapsedMilliseconds;

            /*
            ✅ BULK VERSION:
            - No tracking
            - Optimized batch SQL
            */

            await _context.Products.DeleteFromQueryAsync();

            watch.Restart();

            await _context.BulkInsertAsync(products);

            watch.Stop();
            var bulkTime = watch.ElapsedMilliseconds;

            return Ok(new
            {
                EFCoreTime = efTime,
                BulkTime = bulkTime,
                Improvement = $"{(double)efTime / bulkTime:0.0}x faster 🚀"
            });
        }
    }