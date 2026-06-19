import { TestBed } from '@angular/core/testing';
import { HttpClientTestingModule, HttpTestingController } from '@angular/common/http/testing';
import { ReviewService } from './review.service';
import { environment } from '../../environments/environment';
import { Review } from '../models/review.model';

describe('ReviewService', () => {
  let service: ReviewService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [HttpClientTestingModule],
      providers: [ReviewService]
    });
    service = TestBed.inject(ReviewService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should fetch all reviews via GET', () => {
    const mockReviews: Review[] = [
      { ReviewId: 1, UserId: 1, Subject: 'Great', Body: 'Loved it', Rating: 5, DateCreated: new Date() }
    ];
    service.getAllReview().subscribe(reviews => {
      expect(reviews.length).toBe(1);
      expect(reviews[0].Subject).toBe('Great');
    });
    const req = httpMock.expectOne(`${environment.apiUrl}/api/Review`);
    expect(req.request.method).toBe('GET');
    req.flush(mockReviews);
  });

  it('should fetch reviews by user ID via GET', () => {
    const mockReviews: Review[] = [
      { ReviewId: 2, UserId: 42, Subject: 'Nice', Body: 'Good place', Rating: 4, DateCreated: new Date() }
    ];
    service.getReviewbyUserId(42).subscribe(reviews => {
      expect(reviews[0].UserId).toBe(42);
    });
    const req = httpMock.expectOne(`${environment.apiUrl}/api/Review/user/42`);
    expect(req.request.method).toBe('GET');
    req.flush(mockReviews);
  });

  it('should post a new review via POST', () => {
    const newReview: Review = { ReviewId: 0, UserId: 1, Subject: 'Test', Body: 'Test body', Rating: 3, DateCreated: new Date() };
    service.addReview(newReview).subscribe(r => {
      expect(r.Subject).toBe('Test');
    });
    const req = httpMock.expectOne(`${environment.apiUrl}/api/Review`);
    expect(req.request.method).toBe('POST');
    req.flush({ ...newReview, ReviewId: 10 });
  });
});
