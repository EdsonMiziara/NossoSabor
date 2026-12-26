import { AbstractControl, ValidationErrors } from '@angular/forms';

export const MIN_PASSWORD_LENGTH = 8;

/** Para formulários com os campos newPassword e confirmPassword. */
export function passwordsMatch(group: AbstractControl): ValidationErrors | null {
  const { newPassword, confirmPassword } = group.value as {
    newPassword: string;
    confirmPassword: string;
  };
  return newPassword === confirmPassword ? null : { mismatch: true };
}
