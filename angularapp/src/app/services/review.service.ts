import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Review } from '../models/review.model';
import { environment } from '../../environments/environment';

const API_V1 = '/api/v1';

@Injectable({
  providedIn: 'root'
})
export class ReviewService {
  private readonly base: string = environment.apiUrl + API_V1;

  constructor(private http: HttpClient) {}

  // GET /api/v1/Reviews
  getAllReview(): Observable<Review[]> {
    return this.http.get<Review[]>(`${this.base}/Reviews`);
  }

  // POST /api/v1/Reviews
  addReview(review: Review): Observable<Review> {
    return this.http.post<Review>(`${this.base}/Reviews`, review);
  }

  // GET /api/v1/Users/{userId}/reviews  — user-scoped collection on UsersController
  getReviewbyUserId(userId: number): Observable<Review[]> {
    return this.http.get<Review[]>(`${this.base}/Users/${userId}/reviews`);
  }
}
