import { Component } from '@angular/core';
import { Router } from '@angular/router';
import { User } from 'src/app/models/user.model';
import { AuthService } from 'src/app/services/auth.service';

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
    UserRole: 'Customer'  // Always default to Customer — role assignment is server-controlled
  };
  confirmPassword = '';

  constructor(private authService: AuthService, private router: Router) {}

  OnSubmit(): void {
    if (this.model.Password !== this.confirmPassword) {
      return;
    }
    this.authService.register(this.model).subscribe({
      next: () => { this.router.navigate(['/login']); },
      error: (error) => console.error('Registration error:', error)
    });
  }
}
