import { bootstrapApplication } from '@angular/platform-browser';

import { App } from './app/app';
import { appConfig } from './app/app.config';
import { loadAppConfig } from './app/core/config/app-config';

loadAppConfig()
  .then((config) => bootstrapApplication(App, appConfig(config)))
  .catch((error: unknown) => {
    console.error('StoryApp failed to start:', error);
    const root = document.querySelector('app-root');
    if (root) {
      root.textContent = 'StoryApp could not start. Please reload the page.';
    }
  });
