import { NgOptimizedImage } from '@angular/common';
import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { RATING_SCALE } from '../../core/models';

@Component({
  selector: 'app-about-page',
  imports: [RouterLink, NgOptimizedImage],
  templateUrl: './about-page.html',
  styleUrl: './about-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AboutPage {
  protected readonly scale = RATING_SCALE;

  protected readonly chapters = [
    {
      icon: 'favorite',
      title: 'Quem somos',
      text: 'Somos um casal apaixonado por descobrir novos sabores, viver experiências e criar memórias juntos. O que começou como um simples hobby de sair para comer e conhecer lugares diferentes acabou se transformando em uma das nossas maiores paixões.',
    },
    {
      icon: 'edit_note',
      title: 'Por que criamos este espaço?',
      text: 'Para registrar nossas aventuras, compartilhar descobertas e contar um pouco das experiências que vivemos pelos restaurantes de Uberaba e região. Aqui você encontra avaliações sinceras, nossas impressões sobre cada lugar e aquela dica de quem gosta de experimentar antes de recomendar.',
    },
    {
      icon: 'restaurant',
      title: 'Nosso Sabor',
      text: 'Mais do que dar notas para restaurantes, queremos guardar momentos, conhecer histórias e mostrar que uma boa refeição pode ser o começo de uma grande lembrança.',
    },
  ];

  protected readonly method = [
    {
      icon: 'restaurant',
      label: 'Comida',
      text: 'Sabor, tempero, apresentação e capricho em cada prato.',
    },
    {
      icon: 'room_service',
      label: 'Atendimento',
      text: 'Simpatia, agilidade e aquele cuidado que faz diferença.',
    },
    { icon: 'chair', label: 'Ambiente', text: 'Conforto, decoração, barulho e clima do lugar.' },
    {
      icon: 'payments',
      label: 'Custo-benefício',
      text: 'Se o que pagamos fez sentido pelo que recebemos.',
    },
  ];
}
