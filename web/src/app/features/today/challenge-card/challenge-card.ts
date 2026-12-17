import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Challenge } from '@core/api/models';
import { challengeUnitWord, timeLeft } from '@core/format';
import { Icon } from '@shared/ui/icon/icon';

const TIPS: Record<string, string> = {
  PushUp: 'Tijelo ravno od glave do peta, prsa skoro do poda. Kamera bočno.',
  Squat: 'Kukovi ispod razine koljena. Kamera bočno, cijelo tijelo u kadru.',
  Lunge: 'Stražnje koljeno skoro do poda, izmjenjuj noge. Kamera bočno.',
  Crunch: 'Lopatice od poda, bez povlačenja glave rukama. Kamera bočno.',
  JumpingJack: 'Ruke iznad glave, noge šire od ramena. Kamera sprijeda.',
  Burpee: 'Sklek dolje, skok gore s rukama iznad glave. Cijelo tijelo u kadru.',
  Plank: 'Tijelo ravno, bez propadanja kukova. Kamera bočno.',
  Custom: 'Snimi cijelu vježbu tako da grupa jasno vidi svako ponavljanje.',
};

/** Today's challenge with a countdown, a tip, and what to do next (record, re-record or the verdict). */
@Component({
  selector: 'app-challenge-card',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icon, RouterLink],
  host: { class: 'card flex flex-col gap-[18px] p-6' },
  templateUrl: './challenge-card.html',
})
export class ChallengeCard {
  readonly challenge = input.required<Challenge>();
  /** When today's challenge closes (ISO). */
  readonly deadlineAt = input<string | null>(null);
  /** Current time in ms, for the countdown. */
  readonly now = input.required<number>();

  protected readonly countdown = computed(() => {
    const deadline = this.deadlineAt();
    return deadline ? timeLeft(deadline, this.now()) : '';
  });
  protected readonly unitWord = computed(() => challengeUnitWord(this.challenge()));
  protected readonly tip = computed(() => TIPS[this.challenge().exerciseType] ?? TIPS['Custom']);
}
