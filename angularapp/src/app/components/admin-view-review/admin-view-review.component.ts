import { Component, OnDestroy, OnInit } from '@angular/core';
import { Review } from 'src/app/models/review.model';
import { ReviewService } from 'src/app/services/review.service';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';

@Component({
  selector: 'app-admin-view-review',
  templateUrl: './admin-view-review.component.html',
  styleUrls: ['./admin-view-review.component.css']
})
export class AdminViewReviewComponent implements OnInit, OnDestroy {
  reviews: Review[] = [];
  private destroy$ = new Subject<void>();

  constructor(private reviewService: ReviewService) {}

  ngOnInit(): void {
    this.getAllReviews();
  }

  getAllReviews(): void {
    this.reviewService.getAllReview()
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (data) => { this.reviews = data; },
        error: (error) => console.error('Error fetching reviews:', error)
      });
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
