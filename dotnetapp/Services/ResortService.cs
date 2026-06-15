using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using dotnetapp.Models;
using dotnetapp.Data;
using dotnetapp.Dtos;
using dotnetapp.Exceptions;
using dotnetapp.Mapping;

namespace dotnetapp.Services
{
    public class ResortService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ResortService> _logger;

        public ResortService(ApplicationDbContext context, ILogger<ResortService> logger)
        {
            _context = context;
            _logger  = logger;
        }

        public async Task<IEnumerable<ResortResponse>> GetAllResortsAsync()
        {
            var resorts = await _context.Resorts.ToListAsync();
            return resorts.Select(r => r.ToResponse());
        }

        public async Task<ResortResponse> GetResortByIdAsync(long id)
        {
            var resort = await _context.Resorts.FindAsync(id);
            if (resort == null)
            {
                _logger.LogError("Resort with id {Id} was not found.", id);
                throw new NotFoundException($"Resort with id {id} not found.");
            }
            return resort.ToResponse();
        }

        public async Task<ResortResponse> AddResortAsync(ResortCreateRequest request)
        {
            if (await _context.Resorts.AnyAsync(r => r.ResortName == request.ResortName))
            {
                _logger.LogError("Attempt to create a duplicate resort name: {ResortName}.", request.ResortName);
                throw new ConflictException($"A resort named '{request.ResortName}' already exists.");
            }

            var resort = request.ToEntity();
            _context.Resorts.Add(resort);
            await _context.SaveChangesAsync();
            return resort.ToResponse();
        }

        public async Task<ResortResponse> UpdateResortAsync(long id, ResortUpdateRequest request)
        {
            var existingResort = await _context.Resorts.FindAsync(id);
            if (existingResort == null)
            {
                _logger.LogError("Resort with id {Id} was not found for update.", id);
                throw new NotFoundException($"Resort with id {id} not found.");
            }

            // Check for name collision only if the name is actually changing
            if (existingResort.ResortName != request.ResortName &&
                await _context.Resorts.AnyAsync(r => r.ResortName == request.ResortName))
            {
                _logger.LogError("Attempt to rename resort {Id} to an already-existing name: {ResortName}.", id, request.ResortName);
                throw new ConflictException($"A resort named '{request.ResortName}' already exists.");
            }

            request.ApplyTo(existingResort);
            _context.Resorts.Update(existingResort);
            await _context.SaveChangesAsync();
            return existingResort.ToResponse();
        }

        public async Task DeleteResortAsync(long id)
        {
            var resort = await _context.Resorts.FindAsync(id);
            if (resort == null)
            {
                _logger.LogError("Resort with id {Id} was not found for deletion.", id);
                throw new NotFoundException($"Resort with id {id} not found.");
            }

            // Cascade-delete associated bookings explicitly (EF may not cascade automatically)
            var bookings = await _context.Bookings
                .Where(b => b.ResortId == id)
                .ToListAsync();
            _context.Bookings.RemoveRange(bookings);

            _context.Resorts.Remove(resort);
            await _context.SaveChangesAsync();
        }
    }
}
