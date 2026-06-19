import { Component, HostListener, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from 'src/app/services/auth.service';

@Component({
  selector: 'app-navbar',
  templateUrl: './navbar.component.html',
  styleUrls: ['./navbar.component.css']
})
export class NavbarComponent implements OnInit {
  role = '';
  isScrolled = false;
  isMenuOpen = false;

  constructor(private authService: AuthService, private router: Router) {}

  ngOnInit(): void {
    this.role = this.authService.getUserRole();
  }

  @HostListener('window:scroll')
  onWindowScroll(): void {
    this.isScrolled = window.scrollY > 20;
  }

  getRole(): string {
    return this.authService.getUserRole();
  }

  isLoggedIn(): boolean {
    return this.authService.isLoggedIn();
  }

  toggleMenu(): void {
    this.isMenuOpen = !this.isMenuOpen;
  }

  openDialog(): void {
    const modal = document.getElementById('logoutModal');
    if (modal) { modal.style.display = 'block'; }
  }

  closeDialog(): void {
    const modal = document.getElementById('logoutModal');
    if (modal) { modal.style.display = 'none'; }
  }

  logout(): void {
    this.closeDialog();
    this.authService.logout();
    this.router.navigate(['/login']);
  }
}
