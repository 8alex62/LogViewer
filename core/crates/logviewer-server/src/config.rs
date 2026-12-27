//! Command-line configuration passed by the desktop UI.
//!
//! The shared token is not an argument: other users of the machine can often
//! read the arguments of a process.

use std::net::{Ipv4Addr, SocketAddr};

/// Port used when `--port` is not given.
const DEFAULT_PORT: u16 = 50051;

/// Configuration of the server.
#[derive(Debug)]
pub struct Config {
    port: u16,
}

/// Errors raised by [`Config::from_args`].
#[derive(Debug, thiserror::Error)]
pub enum ConfigError {
    #[error("invalid port: {0:?}")]
    InvalidPort(String),
    #[error("unknown argument: {0:?}")]
    UnknownArgument(String),
}

impl Config {
    /// Reads the arguments that follow the program name.
    pub fn from_args(mut args: impl Iterator<Item = String>) -> Result<Self, ConfigError> {
        let mut port = DEFAULT_PORT;
        while let Some(arg) = args.next() {
            if arg != "--port" {
                return Err(ConfigError::UnknownArgument(arg));
            }
            let value = args.next().unwrap_or_default();
            port = value.parse().map_err(|_| ConfigError::InvalidPort(value))?;
        }
        Ok(Self { port })
    }

    /// Address to listen on: always this machine, never the network.
    pub fn address(&self) -> SocketAddr {
        SocketAddr::from((Ipv4Addr::LOCALHOST, self.port))
    }
}

#[cfg(test)]
mod tests {
    use super::{Config, ConfigError};

    fn config(args: &[&str]) -> Result<Config, ConfigError> {
        Config::from_args(args.iter().map(ToString::to_string))
    }

    #[test]
    fn listens_on_the_default_port() -> Result<(), ConfigError> {
        assert_eq!(config(&[])?.address().to_string(), "127.0.0.1:50051");
        Ok(())
    }

    #[test]
    fn listens_on_the_given_port() -> Result<(), ConfigError> {
        let address = config(&["--port", "6000"])?.address();
        assert_eq!(address.to_string(), "127.0.0.1:6000");
        Ok(())
    }

    #[test]
    fn invalid_or_missing_port_is_refused() {
        for args in [&["--port", "abc"][..], &["--port", "70000"], &["--port"]] {
            assert!(matches!(config(args), Err(ConfigError::InvalidPort(_))));
        }
    }

    #[test]
    fn unknown_argument_is_refused() {
        let result = config(&["--host", "0.0.0.0"]);
        assert!(matches!(result, Err(ConfigError::UnknownArgument(_))));
    }
}
