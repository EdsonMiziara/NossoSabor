import { ChangeDetectionStrategy, Component, forwardRef, inject, signal } from '@angular/core';
import {
  ControlValueAccessor,
  NG_VALIDATORS,
  NG_VALUE_ACCESSOR,
  ValidationErrors,
  Validator,
} from '@angular/forms';
import { problemMessage } from '../../../core/api/problem';
import { ACCEPTED_IMAGE_TYPES, MAX_IMAGE_BYTES, UploadsApi } from '../../../core/api/uploads-api';
import { ImageUrlPipe } from '../../../shared/pipes';

/** Campo de imagem: envia o arquivo para a API e guarda a URL resultante no formulário. */
@Component({
  selector: 'app-image-upload',
  imports: [ImageUrlPipe],
  templateUrl: './image-upload.html',
  styleUrl: './image-upload.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [
    { provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => ImageUpload), multi: true },
    { provide: NG_VALIDATORS, useExisting: forwardRef(() => ImageUpload), multi: true },
  ],
})
export class ImageUpload implements ControlValueAccessor, Validator {
  private readonly uploads = inject(UploadsApi);

  protected readonly accept = ACCEPTED_IMAGE_TYPES;
  protected readonly url = signal<string | null>(null);
  protected readonly uploading = signal(false);
  protected readonly dragging = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly disabled = signal(false);

  private onChange: (url: string | null) => void = () => {};
  private onTouched: () => void = () => {};
  private onValidatorChange: () => void = () => {};

  writeValue(url: string | null): void {
    this.url.set(url);
  }

  registerOnChange(fn: (url: string | null) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(disabled: boolean): void {
    this.disabled.set(disabled);
  }

  /** Deixa o formulário inválido enquanto a foto ainda está sendo enviada. */
  validate(): ValidationErrors | null {
    return this.uploading() ? { uploading: true } : null;
  }

  registerOnValidatorChange(fn: () => void): void {
    this.onValidatorChange = fn;
  }

  protected onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (file) this.upload(file);
  }

  protected onDrop(event: DragEvent): void {
    event.preventDefault();
    this.dragging.set(false);
    const file = event.dataTransfer?.files[0];
    if (file) this.upload(file);
  }

  protected onDragOver(event: DragEvent): void {
    event.preventDefault();
    this.dragging.set(true);
  }

  protected remove(): void {
    this.setUrl(null);
  }

  private upload(file: File): void {
    if (!this.accept.split(',').includes(file.type)) {
      this.error.set('Use uma imagem JPG, PNG, WEBP ou GIF.');
      return;
    }
    if (file.size > MAX_IMAGE_BYTES) {
      this.error.set('A imagem deve ter até 5 MB.');
      return;
    }

    this.error.set(null);
    this.setUploading(true);
    this.uploads.uploadImage(file).subscribe({
      next: (url) => {
        this.setUploading(false);
        this.setUrl(url);
      },
      error: (error: unknown) => {
        this.setUploading(false);
        this.error.set(problemMessage(error, 'Não foi possível enviar a imagem.'));
      },
    });
  }

  private setUploading(uploading: boolean): void {
    this.uploading.set(uploading);
    this.onValidatorChange();
  }

  private setUrl(url: string | null): void {
    this.url.set(url);
    this.onChange(url);
    this.onTouched();
  }
}
