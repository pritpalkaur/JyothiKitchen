import { CartLine } from '../cart/cart';
import { toLineRequests } from './checkout-api';

describe('toLineRequests', () => {
  it('sends dishes by slug with option choices, and deals with per-slot picks; never prices', () => {
    const lines: CartLine[] = [
      { key: 'a', kind: 'item', slug: 'butter-chicken', name: 'Butter Chicken', unitPrice: 999, quantity: 2, details: [], selections: [3, 7] },
      {
        key: 'b', kind: 'deal', slug: 'solo-feast', name: 'Solo Feast', unitPrice: 1, quantity: 1, details: [], selections: [],
        dealSelections: [{ slotId: 10, menuItemIds: [4] }, { slotId: 11, menuItemIds: [8, 8] }],
      },
    ];

    const requests = toLineRequests(lines);

    expect(requests).toEqual([
      { menuItemSlug: 'butter-chicken', dealSlug: null, quantity: 2, optionChoiceIds: [3, 7], dealSelections: null, notes: null },
      {
        menuItemSlug: null, dealSlug: 'solo-feast', quantity: 1, optionChoiceIds: [], notes: null,
        dealSelections: [{ slotId: 10, menuItemIds: [4] }, { slotId: 11, menuItemIds: [8, 8] }],
      },
    ]);
    expect(JSON.stringify(requests)).not.toContain('999');
  });
});
