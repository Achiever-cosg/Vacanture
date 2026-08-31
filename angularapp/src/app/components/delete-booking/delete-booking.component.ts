import { Component, OnDestroy, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { Booking } from 'src/app/models/booking.model';
import { BookingService } from 'src/app/services/booking.service';
import { ToastService } from 'src/app/services/toast.service';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';

@Component({
  selector: 'app-delete-booking',
  templateUrl: './delete-booking.component.html',
  styleUrls: ['./delete-booking.component.css']
})
export class DeleteBookingComponent implements OnInit, OnDestroy {
  bookingId: number;
  booking: Booking = {
    NoOfPersons: 0,
    FromDate: undefined,
    ToDate: undefined,
    Status: '',
    TotalPrice: 0,
    Address: '',
    UserId: 0
  };
  isLoading = false;
  private destroy$ = new Subject<void>();

  constructor(
    private bookingService: BookingService,
    private router: Router,
    private route: ActivatedRoute,
    private toast: ToastService
  ) {}

  ngOnInit(): void {
    this.route.params
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (params) => {
          this.bookingId = +params['id'];
          this.bookingService.getBookingById(this.bookingId)
            .pipe(takeUntil(this.destroy$))
            .subscribe({
              next: (data) => { this.booking = data; },
              error: (err) => this.toast.httpError(err)
            });
        }
      });
  }

  deleteConfirmation(): void {
    this.isLoading = true;
    this.bookingService.deleteBooking(this.bookingId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: () => {
          this.isLoading = false;
          this.toast.success('Booking cancelled', 'Your booking has been removed.');
          this.router.navigate(['/customer-view-booking']);
        },
        error: (err) => {
          this.isLoading = false;
          this.toast.httpError(err);
        }
      });
  }

  cancel(): void {
    this.router.navigate(['/customer-view-booking']);
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
