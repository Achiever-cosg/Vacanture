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
    Password: '',
    UserName: '',
    MobileNumber: '',
    UserRole: 'Customer'
  };
  confirmPassword = '';
  isLoading = false;

  constructor(
    private authService: AuthService,
    private router: Router,
    private toast: ToastService
  ) {}

  OnSubmit(): void {
    if (this.model.Password !== this.confirmPassword) {
      this.toast.warning('Passwords do not match', 'Please make sure both password fields are identical.');
      return;
    }
    this.isLoading = true;
    this.authService.register(this.model).subscribe({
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
