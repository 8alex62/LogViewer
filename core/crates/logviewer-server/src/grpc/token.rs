use std::io::{self, BufRead};

use subtle::ConstantTimeEq;
use tonic::{Request, Status};

/// Secret shared with the desktop UI: other programs of the machine can reach
/// the port of the server, but do not know it.
#[derive(Clone)]
pub struct Token(String);

/// Errors raised by [`Token::read_line`].
#[derive(Debug, thiserror::Error)]
pub enum TokenError {
    #[error("no token: write it on the first line of the standard input")]
    Missing,
    #[error("cannot read the token: {0}")]
    Io(#[from] io::Error),
}

impl Token {
    /// Reads the token, alone on its line.
    pub fn read_line(input: &mut impl BufRead) -> Result<Self, TokenError> {
        let mut line = String::new();
        input.read_line(&mut line)?;
        match line.trim() {
            "" => Err(TokenError::Missing),
            token => Ok(Self(token.to_owned())),
        }
    }

    /// Accepts a request only if it holds `authorization: Bearer <token>`.
    pub fn check(&self, request: Request<()>) -> Result<Request<()>, Status> {
        let given = request
            .metadata()
            .get("authorization")
            .and_then(|value| value.as_bytes().strip_prefix(b"Bearer "))
            .unwrap_or_default();

        // In constant time: the duration of the answer says nothing about the token.
        if bool::from(given.ct_eq(self.0.as_bytes())) {
            Ok(request)
        } else {
            Err(Status::unauthenticated("missing or wrong token"))
        }
    }
}

#[cfg(test)]
mod tests {
    use tonic::{Code, Request};

    use super::{Token, TokenError};

    fn code_with(authorization: Option<&str>) -> Result<Code, Box<dyn std::error::Error>> {
        let token = Token::read_line(&mut "secret\n".as_bytes())?;
        let mut request = Request::new(());
        if let Some(value) = authorization {
            request
                .metadata_mut()
                .insert("authorization", value.parse()?);
        }
        Ok(token.check(request).map_or_else(|s| s.code(), |_| Code::Ok))
    }

    #[test]
    fn the_right_token_is_accepted() -> Result<(), Box<dyn std::error::Error>> {
        assert_eq!(code_with(Some("Bearer secret"))?, Code::Ok);
        Ok(())
    }

    #[test]
    fn any_other_request_is_refused() -> Result<(), Box<dyn std::error::Error>> {
        for value in [
            None,
            Some(""),
            Some("secret"),
            Some("Bearer "),
            Some("Bearer secre"),
            Some("Bearer secret2"),
            Some("Bearer SECRET"),
        ] {
            assert_eq!(code_with(value)?, Code::Unauthenticated, "{value:?}");
        }
        Ok(())
    }

    #[test]
    fn only_the_first_line_is_read() -> Result<(), TokenError> {
        let mut input = "secret\r\nrest".as_bytes();
        assert_eq!(Token::read_line(&mut input)?.0, "secret");
        assert_eq!(input, b"rest");
        Ok(())
    }

    #[test]
    fn a_missing_token_is_refused() {
        for input in ["", "\n", "  \r\n"] {
            let result = Token::read_line(&mut input.as_bytes());
            assert!(matches!(result, Err(TokenError::Missing)));
        }
    }
}
