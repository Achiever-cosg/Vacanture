import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { LoginModel } from 'src/app/models/login.model';
import { AuthService } from 'src/app/services/auth.service';
import { ToastService } from 'src/app/services/toast.service';

@Component({
  selector: 'app-login',
  templateUrl: './login.component.html',
  styleUrls: ['./login.component.css']
})
export class LoginComponent implements OnInit {
  newLogin: LoginModel = { Email: '', Password: '' };
  isLoading = false;
  private returnUrl = '/home';

  constructor(
    private authService: AuthService,
    private router: Router,
    private route: ActivatedRoute,
    private toast: ToastService
  ) {}

  ngOnInit(): void {
    // Capture returnUrl set by AuthGuard so we redirect back after login
    this.returnUrl = this.route.snapshot.queryParams['returnUrl'] || null;
  }

  Login(): void {
    this.isLoading = true;
    this.authService.login(this.newLogin.Email, this.newLogin.Password).subscribe({
      next: () => {
        this.isLoading = false;
        const role = this.authService.getUserRole();
        this.toast.success('Welcome back!', `You are logged in as ${role}.`);

        if (this.returnUrl) {
          // Redirect back to the page the user tried to visit before being sent to login
          this.router.navigateByUrl(this.returnUrl);
        } else if (role === 'Admin') {
          this.router.navigate(['/admin']);
        } else {
          this.router.navigate(['/customer']);
        }
      },
      error: (err) => {
        this.isLoading = false;
        this.toast.httpError(err);
      }
    });
  }
}
