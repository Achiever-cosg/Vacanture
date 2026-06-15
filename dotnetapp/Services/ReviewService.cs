using dotnetapp.Data;
using dotnetapp.Dtos;
using dotnetapp.Exceptions;
using dotnetapp.Mapping;
using dotnetapp.Models;
using Microsoft.EntityFrameworkCore;

namespace dotnetapp.Services
{
    public class ReviewService
    {
        private readonly ApplicationDbContext _context;

        public ReviewService(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Returns all reviews, including the associated <c>User</c> for display name denormalization.
        /// </summary>
        public async Task<List<ReviewResponse>> GetAllReviewsAsync()
        {
            var reviews = await _context.Reviews
                .Include(r => r.User)
                .ToListAsync();

            return reviews.Select(r => r.ToResponse()).ToList();
        }

        /// <summary>
        /// Persists a new review for the specified user.
        /// Throws <see cref="NotFoundException"/> when no <c>User</c> with the given
        /// <c>UserId</c> exists.
        /// </summary>
        public async Task<ReviewResponse> AddReviewAsync(ReviewCreateRequest request)
        {
            bool userExists = await _context.Users!
                .AnyAsync(u => u.UserId == request.UserId);

            if (!userExists)
                throw new NotFoundException($"User {request.UserId} not found.");

            var review = request.ToEntity();
            _context.Reviews!.Add(review);
            await _context.SaveChangesAsync();

            // Reload with navigation so UserName is available for the response DTO.
            await _context.Entry(review).Reference(r => r.User).LoadAsync();

            return review.ToResponse();
        }

        /// <summary>
        /// Returns all reviews submitted by the specified user.
        /// Throws <see cref="NotFoundException"/> when no <c>User</c> with the given
        /// <c>userId</c> exists.
        /// </summary>
        public async Task<IEnumerable<ReviewResponse>> GetReviewByUserIdAsync(long userId)
        {
            bool userExists = await _context.Users!
                .AnyAsync(u => u.UserId == userId);

            if (!userExists)
                throw new NotFoundException($"User {userId} not found.");

            var reviews = await _context.Reviews!
                .Include(r => r.User)
                .Where(r => r.UserId == userId)
                .ToListAsync();

            return reviews.Select(r => r.ToResponse());
        }
    }
}
