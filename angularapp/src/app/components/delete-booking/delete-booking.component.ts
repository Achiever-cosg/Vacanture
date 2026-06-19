import { Component, OnDestroy, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { Booking } from 'src/app/models/booking.model';
import { BookingService } from 'src/app/services/booking.service';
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
  private destroy$ = new Subject<void>();

  constructor(
    private bookingService: BookingService,
    private router: Router,
    private route: ActivatedRoute
  ) {}

  ngOnInit(): void {
    this.route.params
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (params) => {
          this.bookingId = +params['id'];
          this.bookingService.getBookingsByUserId(this.bookingId)
            .pipe(takeUntil(this.destroy$))
            .subscribe({
              next: (data) => { this.booking = data as unknown as Booking; },
              error: (error) => console.error('Error fetching booking:', error)
            });
        }
      });
  }

  deleteConfirmation(): void {
    this.bookingService.deleteBooking(this.bookingId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: () => {
          this.router.navigate(['/customerviewbooking']);
        },
        error: (error) => console.error('Error deleting booking:', error)
      });
  }

  cancel(): void {
    this.router.navigate(['/customerviewbooking']);
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
