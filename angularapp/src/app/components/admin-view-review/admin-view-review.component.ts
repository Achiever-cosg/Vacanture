import { Component, OnDestroy, OnInit } from '@angular/core';
import { Review } from 'src/app/models/review.model';
import { ReviewService } from 'src/app/services/review.service';
import { ToastService } from 'src/app/services/toast.service';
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

  constructor(
    private reviewService: ReviewService,
    private toast: ToastService
  ) {}

  ngOnInit(): void {
    this.reviewService.getAllReview()
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (data) => { this.reviews = data; },
        error: (err) => this.toast.httpError(err)
      });
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
