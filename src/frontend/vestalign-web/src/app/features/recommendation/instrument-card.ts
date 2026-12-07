import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { MatCard, MatCardContent } from '@angular/material/card';
import { RouterLink } from '@angular/router';
import { RankedInstrument } from '../../core/api/recommendations-api';
import { assetClassLabel, riskText, sectionLabel, vehicleLabel } from '../../core/catalog/labels';
import { recommendationText } from '../../core/recommendations/reason-text';

export const CITATION_INCLUDED = 'Citation.Included';

/** One recommended instrument as the Api ranked it: attributes, reasons and prospectus citations. */
@Component({
  selector: 'app-instrument-card',
  imports: [DatePipe, RouterLink, MatCard, MatCardContent],
  templateUrl: './instrument-card.html',
  styleUrl: './instrument-card.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class InstrumentCard {
  readonly ranked = input.required<RankedInstrument>();
  /** Compact cards (the shortlist) leave out the less important attributes. */
  readonly compact = input(false);

  protected readonly included = CITATION_INCLUDED;
  protected readonly text = recommendationText;
  protected readonly vehicleLabel = vehicleLabel;
  protected readonly assetClassLabel = assetClassLabel;
  protected readonly riskText = riskText;
  protected readonly sectionLabel = sectionLabel;
}
