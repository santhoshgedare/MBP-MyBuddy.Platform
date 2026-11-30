import { Component, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from './core/auth/auth.service';

@Component({
  imports: [MatButtonModule, MatSnackBarModule, RouterLink, RouterLinkActive, RouterOutlet],
  selector: 'app-root',
  styleUrl: './app.scss',
  templateUrl: './app.html',
})
export class App {
  private readonly router = inject(Router);
  protected readonly auth = inject(AuthService);
  private readonly snackBar = inject(MatSnackBar);
  protected readonly menuOpen = signal(
    typeof window !== 'undefined' && !!window.matchMedia?.('(min-width: 801px)').matches,
  );
  protected readonly darkTheme = signal(false);

  protected logout(): void {
    this.auth.logout().subscribe({
      next: () => void this.router.navigateByUrl('/login'),
      error: () => this.snackBar.open('Unable to sign out. Check your connection and try again.', 'Close'),
    });
  }
}
