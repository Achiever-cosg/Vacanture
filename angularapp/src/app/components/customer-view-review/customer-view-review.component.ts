import { Component, OnDestroy, OnInit } from '@angular/core';
import { Review } from 'src/app/models/review.model';
import { AuthService } from 'src/app/services/auth.service';
import { ReviewService } from 'src/app/services/review.service';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';

@Component({
  selector: 'app-customer-view-review',
  templateUrl: './customer-view-review.component.html',
  styleUrls: ['./customer-view-review.component.css']
})
export class CustomerViewReviewComponent implements OnInit, OnDestroy {
  reviews: Review[] = [];
  private destroy$ = new Subject<void>();

  constructor(
    private reviewService: ReviewService,
    private authService: AuthService
  ) {}

  ngOnInit(): void {
    const decoded = this.authService.decodeToken();
    if (!decoded) { return; }
    const userId: any = decoded['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'];
    this.reviewService.getReviewbyUserId(userId)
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
