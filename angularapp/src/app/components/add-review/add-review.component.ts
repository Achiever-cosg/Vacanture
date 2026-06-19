import { Component, OnDestroy, OnInit } from '@angular/core';
import { NgForm } from '@angular/forms';
import { Router } from '@angular/router';
import { Review } from 'src/app/models/review.model';
import { AuthService } from 'src/app/services/auth.service';
import { ReviewService } from 'src/app/services/review.service';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';

@Component({
  selector: 'app-add-review',
  templateUrl: './add-review.component.html',
  styleUrls: ['./add-review.component.css']
})
export class AddReviewComponent implements OnInit, OnDestroy {
  newReview: Review = {
    ReviewId: 0,
    UserId: 0,
    Subject: '',
    Body: '',
    Rating: 0,
    DateCreated: new Date()
  };

  private destroy$ = new Subject<void>();

  constructor(
    private reviewService: ReviewService,
    private router: Router,
    private authService: AuthService
  ) {}

  ngOnInit(): void {
    const decoded = this.authService.decodeToken();
    if (decoded) {
      this.newReview.UserId = decoded['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'] || 0;
    }
  }

  addReview(form: NgForm): void {
    if (form.invalid) {
      return;
    }
    this.reviewService.addReview(this.newReview)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: () => {
          this.router.navigate(['/customerviewreview']);
        },
        error: (error) => console.error('Error adding review:', error)
      });
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
