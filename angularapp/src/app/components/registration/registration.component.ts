import { Component } from '@angular/core';
import { Router } from '@angular/router';
import { User } from 'src/app/models/user.model';
import { AuthService } from 'src/app/services/auth.service';
import { ToastService } from 'src/app/services/toast.service';

@Component({
  selector: 'app-registration',
  templateUrl: './registration.component.html',
  styleUrls: ['./registration.component.css']
})
export class RegistrationComponent {
  model: User = {
    Email: '',
    UserName: '',
    MobileNumber: '',
    UserRole: 'Customer'  // Default to Customer
  };
  password = '';  // Separate password field (not in User model)
  confirmPassword = '';
  isLoading = false;

  constructor(
    private authService: AuthService,
    private router: Router,
    private toast: ToastService
  ) {}

  OnSubmit(): void {
    if (this.password !== this.confirmPassword) {
      this.toast.warning('Passwords do not match', 'Please make sure both password fields are identical.');
      return;
    }
    this.isLoading = true;
    
    // Create registration payload with password
    const registrationData = {
      ...this.model,
      Password: this.password
    };
    
    this.authService.register(registrationData as any).subscribe({
      next: () => {
        this.isLoading = false;
        this.toast.success('Account created!', 'You can now sign in with your new account.');
        this.router.navigate(['/login']);
      },
      error: (err) => {
        this.isLoading = false;
        this.toast.httpError(err);
      }
    });
  }
}
