import { Component, OnDestroy, OnInit } from '@angular/core';
import { BookingService } from 'src/app/services/booking.service';
import { ActivatedRoute, Router } from '@angular/router';
import { Booking } from 'src/app/models/booking.model';
import { Resort } from 'src/app/models/resort.model';
import { ResortService } from 'src/app/services/resort.service';
import { AuthService } from 'src/app/services/auth.service';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';

@Component({
  selector: 'app-add-booking',
  templateUrl: './add-booking.component.html',
  styleUrls: ['./add-booking.component.css']
})
export class AddBookingComponent implements OnInit, OnDestroy {
  existingResort: Resort = {
    ResortId: 0,
    ResortName: '',
    ResortImageUrl: '',
    ResortLocation: '',
    ResortAvailableStatus: '',
    Price: 0,
    Capacity: 0,
    Description: ''
  };

  newBooking: Booking = {
    NoOfPersons: 0,
    FromDate: undefined,
    ToDate: undefined,
    Status: 'Pending',
    TotalPrice: 0,
    Address: '',
    UserId: 0,
    ResortId: 0
  };

  resortId: number;
  private destroy$ = new Subject<void>();

  constructor(
    private bookingService: BookingService,
    private resortService: ResortService,
    private router: Router,
    private route: ActivatedRoute,
    private authService: AuthService
  ) {}

  ngOnInit(): void {
    const decoded = this.authService.decodeToken();
    if (decoded) {
      this.newBooking.UserId = decoded['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'];
    }

    this.route.params
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (params) => {
          this.resortId = +params['id'];
          this.resortService.getResortById(this.resortId)
            .pipe(takeUntil(this.destroy$))
            .subscribe({
              next: (data: Resort) => {
                this.existingResort = data;
              },
              error: (error) => console.error('Error fetching resort:', error)
            });
        },
        error: (error) => console.error('Error reading route params:', error)
      });
  }

  openDialog(): void {
    const modal = document.getElementById('paymentModal');
    if (modal) {
      modal.style.display = 'block';
    }
  }

  confirmBooking(): void {
    this.newBooking.ResortId = this.resortId;
    this.bookingService.addBooking(this.newBooking)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (data) => {
          this.newBooking = data;
          this.closeDialog();
          const finalModal = document.getElementById('finalpage');
          if (finalModal) {
            finalModal.style.display = 'block';
          }
        },
        error: (error) => console.error('Error creating booking:', error)
      });
  }

  closeDialog(): void {
    const paymentModal = document.getElementById('paymentModal');
    if (paymentModal) {
      paymentModal.style.display = 'none';
    }
  }

  closeAllModals(): void {
    const paymentModal = document.getElementById('paymentModal');
    const finalModal = document.getElementById('finalpage');
    if (paymentModal) { paymentModal.style.display = 'none'; }
    if (finalModal) { finalModal.style.display = 'none'; }
    this.router.navigate(['/customerviewbooking']);
  }

  cancel(): void {
    this.router.navigate(['/customerviewresort']);
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
