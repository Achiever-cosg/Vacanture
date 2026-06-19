import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Review } from '../models/review.model';
import { environment } from '../../environments/environment';

@Injectable({
  providedIn: 'root'
})
export class ReviewService {
  private readonly apiUrl: string = environment.apiUrl;

  constructor(private http: HttpClient) {}

  getAllReview(): Observable<Review[]> {
    return this.http.get<Review[]>(`${this.apiUrl}/api/Review`);
  }

  addReview(review: Review): Observable<Review> {
    return this.http.post<Review>(`${this.apiUrl}/api/Review`, review);
  }

  getReview(reviewId: number): Observable<Review> {
    return this.http.get<Review>(`${this.apiUrl}/api/Review/${reviewId}`);
  }

  getReviewbyUserId(userId: number): Observable<Review[]> {
    return this.http.get<Review[]>(`${this.apiUrl}/api/Review/user/${userId}`);
  }
}
