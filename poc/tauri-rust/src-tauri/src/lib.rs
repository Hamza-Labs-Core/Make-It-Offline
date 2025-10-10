use serde::{Deserialize, Serialize};
use std::process::Command;
use anyhow::Result;

#[derive(Debug, Serialize, Deserialize)]
struct VideoInfo {
    title: String,
    uploader: String,
    duration: u64,
    view_count: Option<u64>,
    description: Option<String>,
}

#[derive(Debug, Serialize, Deserialize)]
struct DownloadResult {
    success: bool,
    message: String,
    output_path: Option<String>,
}

/// Download a video using yt-dlp
#[tauri::command]
async fn download_video(url: String) -> Result<DownloadResult, String> {
    log::info!("Starting download for URL: {}", url);

    let output = Command::new("yt-dlp")
        .arg("--no-playlist")
        .arg("--format")
        .arg("best")
        .arg("--output")
        .arg("downloads/%(title)s.%(ext)s")
        .arg("--print")
        .arg("after_move:filepath")
        .arg(&url)
        .output()
        .map_err(|e| format!("Failed to execute yt-dlp: {}. Make sure yt-dlp is installed and in PATH.", e))?;

    if output.status.success() {
        let output_path = String::from_utf8_lossy(&output.stdout).trim().to_string();
        log::info!("Download completed: {}", output_path);

        Ok(DownloadResult {
            success: true,
            message: "Video downloaded successfully".to_string(),
            output_path: Some(output_path),
        })
    } else {
        let error = String::from_utf8_lossy(&output.stderr);
        log::error!("Download failed: {}", error);

        Err(format!("Download failed: {}", error))
    }
}

/// Get video information using yt-dlp
#[tauri::command]
async fn get_video_info(url: String) -> Result<VideoInfo, String> {
    log::info!("Fetching info for URL: {}", url);

    let output = Command::new("yt-dlp")
        .arg("--no-playlist")
        .arg("--dump-json")
        .arg("--skip-download")
        .arg(&url)
        .output()
        .map_err(|e| format!("Failed to execute yt-dlp: {}. Make sure yt-dlp is installed and in PATH.", e))?;

    if output.status.success() {
        let json_str = String::from_utf8_lossy(&output.stdout);
        let json: serde_json::Value = serde_json::from_str(&json_str)
            .map_err(|e| format!("Failed to parse JSON: {}", e))?;

        Ok(VideoInfo {
            title: json["title"].as_str().unwrap_or("Unknown").to_string(),
            uploader: json["uploader"].as_str().unwrap_or("Unknown").to_string(),
            duration: json["duration"].as_u64().unwrap_or(0),
            view_count: json["view_count"].as_u64(),
            description: json["description"].as_str().map(|s| s.to_string()),
        })
    } else {
        let error = String::from_utf8_lossy(&output.stderr);
        log::error!("Failed to fetch video info: {}", error);

        Err(format!("Failed to fetch video info: {}", error))
    }
}

/// Get app version
#[tauri::command]
fn app_version() -> String {
    env!("CARGO_PKG_VERSION").to_string()
}

#[cfg_attr(mobile, tauri::mobile_entry_point)]
pub fn run() {
  tauri::Builder::default()
    .setup(|app| {
      if cfg!(debug_assertions) {
        app.handle().plugin(
          tauri_plugin_log::Builder::default()
            .level(log::LevelFilter::Info)
            .build(),
        )?;
      }
      Ok(())
    })
    .invoke_handler(tauri::generate_handler![download_video, get_video_info, app_version])
    .run(tauri::generate_context!())
    .expect("error while running tauri application");
}
