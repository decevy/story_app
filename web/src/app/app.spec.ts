import { provideRouter } from '@angular/router';
import { render } from '@testing-library/angular';

import { App } from './app';

describe('App', () => {
  it('renders the router outlet', async () => {
    const { container } = await render(App, { providers: [provideRouter([])] });

    // The outlet has no role or text, so a selector is the only way to find it.
    expect(container.querySelector('router-outlet')).not.toBeNull();
  });
});
