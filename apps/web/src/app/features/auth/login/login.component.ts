import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import {
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { finalize } from 'rxjs';

import { AuthService } from '../../../core/auth/auth.service';
import { ApiError } from '../../../core/http/api-error.model';

@Component({
  selector: 'lf-login',
  imports: [ReactiveFormsModule],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LoginComponent implements OnInit {
  private readonly activatedRoute = inject(ActivatedRoute);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  readonly checkingSession = signal(true);
  readonly submitting = signal(false);
  readonly submitted = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly passwordVisible = signal(false);

  readonly form = new FormGroup({
    email: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.email],
    }),
    password: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required],
    }),
  });

  ngOnInit(): void {
    this.authService
      .ensureSession()
      .pipe(finalize(() => this.checkingSession.set(false)))
      .subscribe({
        next: (user) => {
          if (user) {
            void this.router.navigateByUrl(this.getReturnUrl());
          }
        },
        error: () => {
          this.errorMessage.set(
            'No fue posible contactar LensFlow API. Puedes intentar nuevamente.',
          );
        },
      });
  }

  submit(): void {
    this.submitted.set(true);
    this.errorMessage.set(null);

    if (this.form.invalid || this.submitting()) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.authService
      .login(this.form.getRawValue())
      .pipe(finalize(() => this.submitting.set(false)))
      .subscribe({
        next: () => void this.router.navigateByUrl(this.getReturnUrl()),
        error: (error: HttpErrorResponse) => {
          const apiError = error.error as ApiError | null;

          this.errorMessage.set(
            error.status === 401
              ? 'El correo o la contraseña no son correctos.'
              : apiError?.message ??
                  'No fue posible iniciar sesión. Inténtalo nuevamente.',
          );
        },
      });
  }

  togglePasswordVisibility(): void {
    this.passwordVisible.update((isVisible) => !isVisible);
  }

  private getReturnUrl(): string {
    const requestedUrl =
      this.activatedRoute.snapshot.queryParamMap.get('returnUrl');

    return requestedUrl?.startsWith('/') && !requestedUrl.startsWith('//')
      ? requestedUrl
      : '/configuracion';
  }
}
