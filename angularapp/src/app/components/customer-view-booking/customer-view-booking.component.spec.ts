import { ComponentFixture, TestBed } from '@angular/core/testing';
import { RouterTestingModule } from '@angular/router/testing';
import { HttpClientTestingModule } from '@angular/common/http/testing';
import { FormsModule } from '@angular/forms';
import { CustomerViewBookingComponent } from './customer-view-booking.component';

describe('CustomerViewBookingComponent', () => {
  let component: CustomerViewBookingComponent;
  let fixture: ComponentFixture<CustomerViewBookingComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      declarations: [CustomerViewBookingComponent],
      imports: [RouterTestingModule, HttpClientTestingModule, FormsModule]
    }).compileComponents();
  });

  beforeEach(() => {
    fixture = TestBed.createComponent(CustomerViewBookingComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('Frontend_should_create_the_customer_view_booking_component', () => {
    expect(component).toBeTruthy();
  });

  it('Frontend_should_contain_my_bookings_heading_in_customer_view_booking_component', () => {
    const componentHTML = fixture.debugElement.nativeElement.outerHTML;
    expect(componentHTML).toContain('My Bookings');
  });
});
