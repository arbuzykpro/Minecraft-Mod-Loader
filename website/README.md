# Minecraft Mod Loader — Website

Static site (HTML/CSS/JS) for the Minecraft Mod Loader. Designed for **Cloudflare Pages** (free tier).

## Deploy to Cloudflare Pages (free)

1. Upload this `website/` folder to Cloudflare Pages (Dashboard → Workers & Pages → Create → Pages → Upload assets), or connect a Git repo.
2. No build command needed. Output directory is the folder containing `index.html`.
3. Your site is live on a `*.pages.dev` URL. Add a custom domain for free.

No server, no database — just static files.

## ⚠️ File size note (Cloudflare Pages 25 MB limit)

The `.exe` is ~122 MB, but Cloudflare Pages caps individual files at 25 MB. So the binary must be hosted separately. **GitHub Releases** is free, requires no credit card, and supports files up to 2 GB:

### One-time GitHub Releases setup (free, no credit card)

1. Create a free GitHub account (github.com) if you don't have one.
2. Create a new repository (e.g. `minecraft-mod-loader`).
3. Go to the repo → **Releases** → **Create a new release**.
4. Choose a tag (e.g. `v1.0.0`) → **Create new tag**.
5. Drag and drop `MinecraftModLoader.exe` into the **"Attach binaries"** area.
6. Click **Publish release**.
7. Right-click the file link → **Copy link address**. It looks like:
   `https://github.com/YOUR_USERNAME/minecraft-mod-loader/releases/download/v1.0.0/MinecraftModLoader.exe`
8. Paste it into `version.json` → `downloadUrl`.
9. Deploy the `website/` folder to Cloudflare Pages. The download button now downloads the file directly from GitHub.

### Updating the download (new release)

1. Build the new `MinecraftModLoader.exe`.
2. Create a new GitHub Release and attach the new exe.
3. Edit `version.json`:
   - bump `version`
   - update `releaseDate`, `fileSize`
   - set `downloadUrl` to the new release asset URL
   - prepend a new entry to `changelog`
4. Redeploy / push. Cloudflare redeploys automatically. The site reads `version.json` at runtime.

## Files

- `index.html` — page structure
- `style.css` — Minecraft-themed dark UI
- `script.js` — particles, scroll reveals, version.json loading
- `version.json` — version + download URL + changelog (edit this to release updates)
- `assets/mc-bg.webp` — background wallpaper (replace with your own)