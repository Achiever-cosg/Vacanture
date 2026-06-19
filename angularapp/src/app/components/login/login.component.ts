import { Component } from '@angular/core';
import { Router } from '@angular/router';
import { LoginModel } from 'src/app/models/login.model';
import { AuthService } from 'src/app/services/auth.service';

@Component({
  selector: 'app-login',
  templateUrl: './login.component.html',
  styleUrls: ['./login.component.css']
})
export class LoginComponent {
  newLogin: LoginModel = { Email: '', Password: '' };

  constructor(private authService: AuthService, private router: Router) {}

  Login(): void {
    this.authService.login(this.newLogin.Email, this.newLogin.Password).subscribe({
      next: () => {
        const role = this.authService.getUserRole();
        if (role === 'Admin') {
          this.router.navigate(['/admin']);
        } else {
          this.router.navigate(['/customer']);
        }
      },
      error: (err) => console.error('Login error:', err)
    });
  }
}
