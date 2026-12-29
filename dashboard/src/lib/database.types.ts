
export type Json = string | number | boolean | null | { [key: string]: Json | undefined } | Json[]

export type Database = {
  
  "public": {
          Tables: {
            "attempts": {
                  Row: {
                    "attempt_number": number,"client_version": string | null,"completion_time_ms": number | null,"critical_errors": number | null,"end_reason": string | null,"ended_at": string | null,"errors_total": number,"guided": boolean,"helps_total": number,"id": string,"level": number | null,"objectives_completed": number,"objectives_total": number | null,"outcome": string | null,"points_total": number,"scenario_id": string,"scenario_version": string,"sequence_respected": boolean | null,"session_id": string,"situation_id": string | null,"started_at": string,"variant_id": string | null
                  }
                  ComputedFields: never
                  Insert: {
                    "attempt_number": number,"client_version"?: string | null,"completion_time_ms"?: number | null,"critical_errors"?: number | null,"end_reason"?: string | null,"ended_at"?: string | null,"errors_total"?: number,"guided"?: boolean,"helps_total"?: number,"id": string,"level"?: number | null,"objectives_completed"?: number,"objectives_total"?: number | null,"outcome"?: string | null,"points_total"?: number,"scenario_id": string,"scenario_version": string,"sequence_respected"?: boolean | null,"session_id": string,"situation_id"?: string | null,"started_at": string,"variant_id"?: string | null
                  }
                  Update: {
                    "attempt_number"?: number,"client_version"?: string | null,"completion_time_ms"?: number | null,"critical_errors"?: number | null,"end_reason"?: string | null,"ended_at"?: string | null,"errors_total"?: number,"guided"?: boolean,"helps_total"?: number,"id"?: string,"level"?: number | null,"objectives_completed"?: number,"objectives_total"?: number | null,"outcome"?: string | null,"points_total"?: number,"scenario_id"?: string,"scenario_version"?: string,"sequence_respected"?: boolean | null,"session_id"?: string,"situation_id"?: string | null,"started_at"?: string,"variant_id"?: string | null
                  }
                  Relationships: [
                    {
      foreignKeyName: "attempts_session_id_fkey"
      columns: ["session_id"]
isOneToOne: false
      referencedRelation: "sessions"
      referencedColumns: ["id"]
    }
                  ]
                },"browser_builds": {
                  Row: {
                    "published_at": string,"scenario_id": string,"url": string
                  }
                  ComputedFields: never
                  Insert: {
                    "published_at"?: string,"scenario_id": string,"url": string
                  }
                  Update: {
                    "published_at"?: string,"scenario_id"?: string,"url"?: string
                  }
                  Relationships: [
                    
                  ]
                },"class_meetings": {
                  Row: {
                    "class_id": string,"created_at": string,"id": string,"kind": string,"note": string | null,"place": string,"starts_at": string
                  }
                  ComputedFields: never
                  Insert: {
                    "class_id": string,"created_at"?: string,"id"?: string,"kind"?: string,"note"?: string | null,"place": string,"starts_at": string
                  }
                  Update: {
                    "class_id"?: string,"created_at"?: string,"id"?: string,"kind"?: string,"note"?: string | null,"place"?: string,"starts_at"?: string
                  }
                  Relationships: [
                    {
      foreignKeyName: "class_meetings_class_id_fkey"
      columns: ["class_id"]
isOneToOne: false
      referencedRelation: "classes"
      referencedColumns: ["id"]
    }
                  ]
                },"class_members": {
                  Row: {
                    "added_at": string,"class_id": string,"participant_id": string
                  }
                  ComputedFields: never
                  Insert: {
                    "added_at"?: string,"class_id": string,"participant_id": string
                  }
                  Update: {
                    "added_at"?: string,"class_id"?: string,"participant_id"?: string
                  }
                  Relationships: [
                    {
      foreignKeyName: "class_members_class_id_fkey"
      columns: ["class_id"]
isOneToOne: false
      referencedRelation: "classes"
      referencedColumns: ["id"]
    },{
      foreignKeyName: "class_members_participant_id_fkey"
      columns: ["participant_id"]
isOneToOne: false
      referencedRelation: "profiles"
      referencedColumns: ["id"]
    }
                  ]
                },"class_posts": {
                  Row: {
                    "author_id": string | null,"body": string | null,"class_id": string,"created_at": string,"id": string,"kind": string,"lesson_id": string | null,"meeting_id": string | null
                  }
                  ComputedFields: never
                  Insert: {
                    "author_id"?: string | null,"body"?: string | null,"class_id": string,"created_at"?: string,"id"?: string,"kind": string,"lesson_id"?: string | null,"meeting_id"?: string | null
                  }
                  Update: {
                    "author_id"?: string | null,"body"?: string | null,"class_id"?: string,"created_at"?: string,"id"?: string,"kind"?: string,"lesson_id"?: string | null,"meeting_id"?: string | null
                  }
                  Relationships: [
                    {
      foreignKeyName: "class_posts_author_id_fkey"
      columns: ["author_id"]
isOneToOne: false
      referencedRelation: "profiles"
      referencedColumns: ["id"]
    },{
      foreignKeyName: "class_posts_class_id_fkey"
      columns: ["class_id"]
isOneToOne: false
      referencedRelation: "classes"
      referencedColumns: ["id"]
    },{
      foreignKeyName: "class_posts_meeting_same_class"
      columns: ["meeting_id","class_id"]
isOneToOne: false
      referencedRelation: "class_meetings"
      referencedColumns: ["id","class_id"]
    }
                  ]
                },"class_trainers": {
                  Row: {
                    "added_at": string,"class_id": string,"trainer_id": string
                  }
                  ComputedFields: never
                  Insert: {
                    "added_at"?: string,"class_id": string,"trainer_id": string
                  }
                  Update: {
                    "added_at"?: string,"class_id"?: string,"trainer_id"?: string
                  }
                  Relationships: [
                    {
      foreignKeyName: "class_trainers_class_id_fkey"
      columns: ["class_id"]
isOneToOne: false
      referencedRelation: "classes"
      referencedColumns: ["id"]
    },{
      foreignKeyName: "class_trainers_trainer_id_fkey"
      columns: ["trainer_id"]
isOneToOne: false
      referencedRelation: "profiles"
      referencedColumns: ["id"]
    }
                  ]
                },"classes": {
                  Row: {
                    "archived_at": string | null,"browser_training": boolean,"course_id": string | null,"cover_drawing": number,"cover_image": string | null,"cover_position": number,"cover_tint": number,"created_at": string,"id": string,"name": string,"scenario_id": string,"trainer_id": string
                  }
                  ComputedFields: never
                  Insert: {
                    "archived_at"?: string | null,"browser_training"?: boolean,"course_id"?: string | null,"cover_drawing"?: number,"cover_image"?: string | null,"cover_position"?: number,"cover_tint"?: number,"created_at"?: string,"id"?: string,"name": string,"scenario_id": string,"trainer_id": string
                  }
                  Update: {
                    "archived_at"?: string | null,"browser_training"?: boolean,"course_id"?: string | null,"cover_drawing"?: number,"cover_image"?: string | null,"cover_position"?: number,"cover_tint"?: number,"created_at"?: string,"id"?: string,"name"?: string,"scenario_id"?: string,"trainer_id"?: string
                  }
                  Relationships: [
                    {
      foreignKeyName: "classes_trainer_id_fkey"
      columns: ["trainer_id"]
isOneToOne: false
      referencedRelation: "profiles"
      referencedColumns: ["id"]
    }
                  ]
                },"courses": {
                  Row: {
                    "content": NonNullable<Json>,"course_id": string,"published_at": string,"scenario_id": string | null,"title": string | null,"version": string
                  }
                  ComputedFields: never
                  Insert: {
                    "content": NonNullable<Json>,"course_id": string,"published_at"?: string,"scenario_id"?: never,"title"?: never,"version": string
                  }
                  Update: {
                    "content"?: NonNullable<Json>,"course_id"?: string,"published_at"?: string,"scenario_id"?: never,"title"?: never,"version"?: string
                  }
                  Relationships: [
                    
                  ]
                },"entry_quiz_results": {
                  Row: {
                    "answers": NonNullable<Json>,"completed_at": string,"correct_answers": number,"course_id": string,"course_version": string,"participant_id": string,"total_questions": number
                  }
                  ComputedFields: never
                  Insert: {
                    "answers": NonNullable<Json>,"completed_at"?: string,"correct_answers"?: number,"course_id": string,"course_version": string,"participant_id": string,"total_questions"?: number
                  }
                  Update: {
                    "answers"?: NonNullable<Json>,"completed_at"?: string,"correct_answers"?: number,"course_id"?: string,"course_version"?: string,"participant_id"?: string,"total_questions"?: number
                  }
                  Relationships: [
                    {
      foreignKeyName: "entry_quiz_results_course_id_course_version_fkey"
      columns: ["course_id","course_version"]
isOneToOne: false
      referencedRelation: "courses"
      referencedColumns: ["course_id","version"]
    },{
      foreignKeyName: "entry_quiz_results_course_id_course_version_fkey"
      columns: ["course_id","course_version"]
isOneToOne: false
      referencedRelation: "courses_latest"
      referencedColumns: ["course_id","version"]
    },{
      foreignKeyName: "entry_quiz_results_participant_id_fkey"
      columns: ["participant_id"]
isOneToOne: false
      referencedRelation: "profiles"
      referencedColumns: ["id"]
    }
                  ]
                },"events": {
                  Row: {
                    "attempt_id": string | null,"event_id": string,"occurred_at": string,"payload": NonNullable<Json>,"received_at": string,"scenario_id": string,"scenario_version": string,"schema_version": number,"seq": number,"session_id": string,"type": string
                  }
                  ComputedFields: never
                  Insert: {
                    "attempt_id"?: string | null,"event_id": string,"occurred_at": string,"payload"?: NonNullable<Json>,"received_at"?: string,"scenario_id": string,"scenario_version": string,"schema_version": number,"seq": number,"session_id": string,"type": string
                  }
                  Update: {
                    "attempt_id"?: string | null,"event_id"?: string,"occurred_at"?: string,"payload"?: NonNullable<Json>,"received_at"?: string,"scenario_id"?: string,"scenario_version"?: string,"schema_version"?: number,"seq"?: number,"session_id"?: string,"type"?: string
                  }
                  Relationships: [
                    {
      foreignKeyName: "events_session_id_fkey"
      columns: ["session_id"]
isOneToOne: false
      referencedRelation: "sessions"
      referencedColumns: ["id"]
    }
                  ]
                },"organization_courses": {
                  Row: {
                    "added_at": string,"course_id": string,"organization_id": string
                  }
                  ComputedFields: never
                  Insert: {
                    "added_at"?: string,"course_id": string,"organization_id": string
                  }
                  Update: {
                    "added_at"?: string,"course_id"?: string,"organization_id"?: string
                  }
                  Relationships: [
                    {
      foreignKeyName: "organization_courses_organization_id_fkey"
      columns: ["organization_id"]
isOneToOne: false
      referencedRelation: "organizations"
      referencedColumns: ["id"]
    }
                  ]
                },"organizations": {
                  Row: {
                    "created_at": string,"id": string,"name": string
                  }
                  ComputedFields: never
                  Insert: {
                    "created_at"?: string,"id"?: string,"name": string
                  }
                  Update: {
                    "created_at"?: string,"id"?: string,"name"?: string
                  }
                  Relationships: [
                    
                  ]
                },"pairing_failures": {
                  Row: {
                    "failed_at": string,"id": number,"origin_hash": string | null
                  }
                  ComputedFields: never
                  Insert: {
                    "failed_at"?: string,"id"?: never,"origin_hash"?: string | null
                  }
                  Update: {
                    "failed_at"?: string,"id"?: never,"origin_hash"?: string | null
                  }
                  Relationships: [
                    
                  ]
                },"privacy_acceptances": {
                  Row: {
                    "accepted_at": string,"notice_version": string,"participant_id": string,"source": string
                  }
                  ComputedFields: never
                  Insert: {
                    "accepted_at"?: string,"notice_version": string,"participant_id": string,"source": string
                  }
                  Update: {
                    "accepted_at"?: string,"notice_version"?: string,"participant_id"?: string,"source"?: string
                  }
                  Relationships: [
                    {
      foreignKeyName: "privacy_acceptances_notice_version_fkey"
      columns: ["notice_version"]
isOneToOne: false
      referencedRelation: "privacy_notices"
      referencedColumns: ["version"]
    },{
      foreignKeyName: "privacy_acceptances_participant_id_fkey"
      columns: ["participant_id"]
isOneToOne: false
      referencedRelation: "profiles"
      referencedColumns: ["id"]
    }
                  ]
                },"privacy_notices": {
                  Row: {
                    "content": string,"published_at": string,"version": string
                  }
                  ComputedFields: never
                  Insert: {
                    "content": string,"published_at"?: string,"version": string
                  }
                  Update: {
                    "content"?: string,"published_at"?: string,"version"?: string
                  }
                  Relationships: [
                    
                  ]
                },"profiles": {
                  Row: {
                    "avatar_path": string | null,"bio": string | null,"contact_email": string | null,"created_at": string,"display_name": string | null,"first_name": string | null,"id": string,"last_name": string | null,"organization_id": string | null,"participant_code": string | null,"role": Database["public"]['Enums']["user_role"],"trainer_id": string | null
                  }
                  ComputedFields: never
                  Insert: {
                    "avatar_path"?: string | null,"bio"?: string | null,"contact_email"?: string | null,"created_at"?: string,"display_name"?: string | null,"first_name"?: string | null,"id": string,"last_name"?: string | null,"organization_id"?: string | null,"participant_code"?: string | null,"role": Database["public"]['Enums']["user_role"],"trainer_id"?: string | null
                  }
                  Update: {
                    "avatar_path"?: string | null,"bio"?: string | null,"contact_email"?: string | null,"created_at"?: string,"display_name"?: string | null,"first_name"?: string | null,"id"?: string,"last_name"?: string | null,"organization_id"?: string | null,"participant_code"?: string | null,"role"?: Database["public"]['Enums']["user_role"],"trainer_id"?: string | null
                  }
                  Relationships: [
                    {
      foreignKeyName: "profiles_organization_id_fkey"
      columns: ["organization_id"]
isOneToOne: false
      referencedRelation: "organizations"
      referencedColumns: ["id"]
    },{
      foreignKeyName: "profiles_trainer_id_fkey"
      columns: ["trainer_id"]
isOneToOne: false
      referencedRelation: "profiles"
      referencedColumns: ["id"]
    }
                  ]
                },"scenarios": {
                  Row: {
                    "catalog": NonNullable<Json>,"name": string | null,"published_at": string,"scenario_id": string,"version": string
                  }
                  ComputedFields: never
                  Insert: {
                    "catalog": NonNullable<Json>,"name"?: never,"published_at"?: string,"scenario_id": string,"version": string
                  }
                  Update: {
                    "catalog"?: NonNullable<Json>,"name"?: never,"published_at"?: string,"scenario_id"?: string,"version"?: string
                  }
                  Relationships: [
                    
                  ]
                },"session_pairings": {
                  Row: {
                    "code_hash": string,"created_at": string,"expires_at": string,"id": number,"session_id": string,"used_at": string | null
                  }
                  ComputedFields: never
                  Insert: {
                    "code_hash": string,"created_at"?: string,"expires_at": string,"id"?: never,"session_id": string,"used_at"?: string | null
                  }
                  Update: {
                    "code_hash"?: string,"created_at"?: string,"expires_at"?: string,"id"?: never,"session_id"?: string,"used_at"?: string | null
                  }
                  Relationships: [
                    {
      foreignKeyName: "session_pairings_session_id_fkey"
      columns: ["session_id"]
isOneToOne: false
      referencedRelation: "sessions"
      referencedColumns: ["id"]
    }
                  ]
                },"session_tokens": {
                  Row: {
                    "created_at": string,"expires_at": string,"session_id": string,"token_hash": string
                  }
                  ComputedFields: never
                  Insert: {
                    "created_at"?: string,"expires_at"?: string,"session_id": string,"token_hash": string
                  }
                  Update: {
                    "created_at"?: string,"expires_at"?: string,"session_id"?: string,"token_hash"?: string
                  }
                  Relationships: [
                    {
      foreignKeyName: "session_tokens_session_id_fkey"
      columns: ["session_id"]
isOneToOne: false
      referencedRelation: "sessions"
      referencedColumns: ["id"]
    }
                  ]
                },"sessions": {
                  Row: {
                    "class_id": string | null,"close_reason": string | null,"closed_at": string | null,"created_at": string,"guided": boolean,"id": string,"last_activity_at": string,"participant_id": string | null,"scenario_id": string,"situation_id": string | null,"situation_random": boolean,"started_at": string | null,"status": Database["public"]['Enums']["session_status"],"trainer_id": string
                  }
                  ComputedFields: never
                  Insert: {
                    "class_id"?: string | null,"close_reason"?: string | null,"closed_at"?: string | null,"created_at"?: string,"guided"?: boolean,"id"?: string,"last_activity_at"?: string,"participant_id"?: string | null,"scenario_id": string,"situation_id"?: string | null,"situation_random"?: boolean,"started_at"?: string | null,"status"?: Database["public"]['Enums']["session_status"],"trainer_id": string
                  }
                  Update: {
                    "class_id"?: string | null,"close_reason"?: string | null,"closed_at"?: string | null,"created_at"?: string,"guided"?: boolean,"id"?: string,"last_activity_at"?: string,"participant_id"?: string | null,"scenario_id"?: string,"situation_id"?: string | null,"situation_random"?: boolean,"started_at"?: string | null,"status"?: Database["public"]['Enums']["session_status"],"trainer_id"?: string
                  }
                  Relationships: [
                    {
      foreignKeyName: "sessions_class_id_fkey"
      columns: ["class_id"]
isOneToOne: false
      referencedRelation: "classes"
      referencedColumns: ["id"]
    },{
      foreignKeyName: "sessions_participant_id_fkey"
      columns: ["participant_id"]
isOneToOne: false
      referencedRelation: "profiles"
      referencedColumns: ["id"]
    },{
      foreignKeyName: "sessions_trainer_id_fkey"
      columns: ["trainer_id"]
isOneToOne: false
      referencedRelation: "profiles"
      referencedColumns: ["id"]
    }
                  ]
                },"study_materials": {
                  Row: {
                    "content": NonNullable<Json>,"published_at": string,"scenario_id": string,"title": string | null,"version": string
                  }
                  ComputedFields: never
                  Insert: {
                    "content": NonNullable<Json>,"published_at"?: string,"scenario_id": string,"title"?: never,"version": string
                  }
                  Update: {
                    "content"?: NonNullable<Json>,"published_at"?: string,"scenario_id"?: string,"title"?: never,"version"?: string
                  }
                  Relationships: [
                    
                  ]
                },"study_progress": {
                  Row: {
                    "completed_at": string,"correct_answers": number,"lesson_id": string,"material_version": string,"participant_id": string,"scenario_id": string,"total_questions": number
                  }
                  ComputedFields: never
                  Insert: {
                    "completed_at"?: string,"correct_answers": number,"lesson_id": string,"material_version": string,"participant_id": string,"scenario_id": string,"total_questions": number
                  }
                  Update: {
                    "completed_at"?: string,"correct_answers"?: number,"lesson_id"?: string,"material_version"?: string,"participant_id"?: string,"scenario_id"?: string,"total_questions"?: number
                  }
                  Relationships: [
                    {
      foreignKeyName: "study_progress_participant_id_fkey"
      columns: ["participant_id"]
isOneToOne: false
      referencedRelation: "profiles"
      referencedColumns: ["id"]
    },{
      foreignKeyName: "study_progress_scenario_id_material_version_fkey"
      columns: ["scenario_id","material_version"]
isOneToOne: false
      referencedRelation: "study_materials"
      referencedColumns: ["scenario_id","version"]
    },{
      foreignKeyName: "study_progress_scenario_id_material_version_fkey"
      columns: ["scenario_id","material_version"]
isOneToOne: false
      referencedRelation: "study_materials_latest"
      referencedColumns: ["scenario_id","version"]
    }
                  ]
                },"xapi_outbox": {
                  Row: {
                    "created_at": string,"event_id": string,"id": number,"last_error": string | null,"next_attempt_at": string,"send_attempts": number,"sent_at": string | null,"statement": NonNullable<Json>,"statement_id": string,"status": Database["public"]['Enums']["xapi_status"]
                  }
                  ComputedFields: never
                  Insert: {
                    "created_at"?: string,"event_id": string,"id"?: never,"last_error"?: string | null,"next_attempt_at"?: string,"send_attempts"?: number,"sent_at"?: string | null,"statement": NonNullable<Json>,"statement_id"?: string,"status"?: Database["public"]['Enums']["xapi_status"]
                  }
                  Update: {
                    "created_at"?: string,"event_id"?: string,"id"?: never,"last_error"?: string | null,"next_attempt_at"?: string,"send_attempts"?: number,"sent_at"?: string | null,"statement"?: NonNullable<Json>,"statement_id"?: string,"status"?: Database["public"]['Enums']["xapi_status"]
                  }
                  Relationships: [
                    {
      foreignKeyName: "xapi_outbox_event_id_fkey"
      columns: ["event_id"]
isOneToOne: false
      referencedRelation: "attempt_errors"
      referencedColumns: ["event_id"]
    },{
      foreignKeyName: "xapi_outbox_event_id_fkey"
      columns: ["event_id"]
isOneToOne: false
      referencedRelation: "attempt_helps"
      referencedColumns: ["event_id"]
    },{
      foreignKeyName: "xapi_outbox_event_id_fkey"
      columns: ["event_id"]
isOneToOne: false
      referencedRelation: "events"
      referencedColumns: ["event_id"]
    }
                  ]
                }
          }
          Views: {
            "attempt_errors": {
                  Row: {
                    "attempt_id": string | null,"code": string | null,"critical": boolean | null,"event_id": string,"kind": string | null,"label": string | null,"occurred_at": string,"related_choice_id": string | null,"session_id": string
                  }
                  ComputedFields: never
                  Relationships: [
                    {
      foreignKeyName: "events_session_id_fkey"
      columns: ["session_id"]
isOneToOne: false
      referencedRelation: "sessions"
      referencedColumns: ["id"]
    }
                  ]
                },"attempt_helps": {
                  Row: {
                    "attempt_id": string | null,"error_code": string | null,"error_label": string | null,"event_id": string,"kind": string | null,"objective_id": string | null,"objective_label": string | null,"occurred_at": string,"seq": number,"session_id": string
                  }
                  ComputedFields: never
                  Insert: {
                           "attempt_id"?: string | null,"error_code"?: never,"error_label"?: never,"event_id"?: string | null,"kind"?: never,"objective_id"?: never,"objective_label"?: never,"occurred_at"?: string | null,"seq"?: number | null,"session_id"?: string | null
                         }
                        Update: {
                           "attempt_id"?: string | null,"error_code"?: never,"error_label"?: never,"event_id"?: string | null,"kind"?: never,"objective_id"?: never,"objective_label"?: never,"occurred_at"?: string | null,"seq"?: number | null,"session_id"?: string | null
                         }
                        Relationships: [
                    {
      foreignKeyName: "events_session_id_fkey"
      columns: ["session_id"]
isOneToOne: false
      referencedRelation: "sessions"
      referencedColumns: ["id"]
    }
                  ]
                },"attempt_overview": {
                  Row: {
                    "attempt_id": string,"attempt_number": number,"class_id": string | null,"completion_time_ms": number | null,"critical_errors": number | null,"end_reason": string | null,"ended_at": string | null,"errors_total": number,"guided": boolean,"helps_total": number,"level": number | null,"objectives_completed": number,"objectives_total": number | null,"outcome": string | null,"participant_code": string | null,"participant_id": string | null,"points_total": number,"scenario_id": string,"scenario_name": string | null,"scenario_version": string,"sequence_respected": boolean | null,"session_id": string,"situation_id": string | null,"situation_label": string | null,"started_at": string,"trainer_id": string
                  }
                  ComputedFields: never
                  Relationships: [
                    {
      foreignKeyName: "attempts_session_id_fkey"
      columns: ["session_id"]
isOneToOne: false
      referencedRelation: "sessions"
      referencedColumns: ["id"]
    },{
      foreignKeyName: "sessions_class_id_fkey"
      columns: ["class_id"]
isOneToOne: false
      referencedRelation: "classes"
      referencedColumns: ["id"]
    },{
      foreignKeyName: "sessions_participant_id_fkey"
      columns: ["participant_id"]
isOneToOne: false
      referencedRelation: "profiles"
      referencedColumns: ["id"]
    },{
      foreignKeyName: "sessions_trainer_id_fkey"
      columns: ["trainer_id"]
isOneToOne: false
      referencedRelation: "profiles"
      referencedColumns: ["id"]
    }
                  ]
                },"courses_latest": {
                  Row: {
                    "content": NonNullable<Json>,"course_id": string,"published_at": string,"scenario_id": string | null,"title": string | null,"version": string
                  }
                  ComputedFields: never
                  Relationships: [
                    
                  ]
                },"scenarios_latest": {
                  Row: {
                    "catalog": NonNullable<Json>,"name": string | null,"published_at": string,"scenario_id": string,"version": string
                  }
                  ComputedFields: never
                  Relationships: [
                    
                  ]
                },"study_materials_latest": {
                  Row: {
                    "content": NonNullable<Json>,"published_at": string,"scenario_id": string,"title": string | null,"version": string
                  }
                  ComputedFields: never
                  Relationships: [
                    
                  ]
                }
          }
          Functions: {
            "app_role":
{ Args: Record<PropertyKey, never>; Returns: Database["public"]['Enums']["user_role"]
                           },
"can_see_session":
{ Args: { "p_session_id": string }; Returns: boolean
                           },
"can_train_in_browser":
{ Args: { "p_scenario_id": string }; Returns: boolean
                           },
"catalog_critical":
{ Args: { "p_code": string,"p_kind": string,"p_scenario_id": string,"p_version": string }; Returns: boolean
                           },
"catalog_label":
{ Args: { "p_code": string,"p_kind": string,"p_scenario_id": string,"p_version": string }; Returns: string
                           },
"catalog_situations_valid":
{ Args: { "p_catalog": Json }; Returns: boolean
                           },
"claim_xapi_batch":
{ Args: { "p_limit"?: number }; Returns: {
              "id": number,"statement": Json,"statement_id": string
            }[]
                           },
"class_people":
{ Args: { "p_class_id": string }; Returns: {
              "bio": string,"contact_email": string,"first_name": string,"is_me": boolean,"is_owner": boolean,"kind": string,"last_name": string,"organization": string,"person_id": string
            }[]
                           },
"class_trainer_candidates":
{ Args: { "p_class_id": string }; Returns: {
              "display_name": string,"id": string
            }[]
                           },
"close_inactive_sessions":
{ Args: { "p_minutes"?: number }; Returns: number
                           },
"course_situations":
{ Args: { "p_course_id": string,"p_scenario_id": string }; Returns: (string)[]
                           },
"create_meeting_post":
{ Args: { "p_class_id": string,"p_kind": string,"p_note": string,"p_place": string,"p_starts_at": string }; Returns: string
                           },
"create_pairing_code":
{ Args: { "p_session_id": string }; Returns: {
              "pairing_code": string,"pairing_expires_at": string
            }[]
                           },
"current_privacy_notice_version":
{ Args: Record<PropertyKey, never>; Returns: string
                           },
"frequent_errors":
{ Args: { "p_scenario_id": string }; Returns: {
              "code": string,"kind": string,"label": string,"occurrences": number,"sessions": number
            }[]
                           },
"ingest_events":
{ Args: { "p_items": Json,"p_session_id": string }; Returns: Json
                           },
"is_admin":
{ Args: Record<PropertyKey, never>; Returns: boolean
                           },
"is_class_owner":
{ Args: { "p_class_id": string }; Returns: boolean
                           },
"is_class_trainer":
{ Args: { "p_class_id": string }; Returns: boolean
                           },
"is_my_class":
{ Args: { "p_class_id": string }; Returns: boolean
                           },
"is_my_student":
{ Args: { "student_id": string }; Returns: boolean
                           },
"is_shared_course_student":
{ Args: { "p_course_id": string,"p_student_id": string }; Returns: boolean
                           },
"is_shared_student":
{ Args: { "p_student_id": string }; Returns: boolean
                           },
"is_staff_of_my_classes":
{ Args: { "p_profile": string }; Returns: boolean
                           },
"is_trainer":
{ Args: Record<PropertyKey, never>; Returns: boolean
                           },
"mark_xapi_failed":
{ Args: { "p_error": string,"p_id": number }; Returns: undefined
                           },
"mark_xapi_sent":
{ Args: { "p_ids": (number)[] }; Returns: number
                           },
"my_organization":
{ Args: Record<PropertyKey, never>; Returns: string
                           },
"pair_device":
{ Args: { "p_code": string,"p_origin"?: string }; Returns: Json
                           },
"privacy_required":
{ Args: { "student_id": string }; Returns: boolean
                           },
"session_for_token":
{ Args: { "p_token": string }; Returns: string
                           },
"set_my_avatar":
{ Args: { "p_path": string }; Returns: boolean
                           },
"set_my_contacts":
{ Args: { "p_bio": string,"p_contact_email": string }; Returns: boolean
                           },
"set_my_name":
{ Args: { "p_first_name": string,"p_last_name": string }; Returns: boolean
                           },
"set_student_name":
{ Args: { "p_first_name": string,"p_last_name": string,"p_student_id": string }; Returns: boolean
                           },
"sha256_hex":
{ Args: { "value": string }; Returns: string
                           },
"trigger_xapi_sender":
{ Args: Record<PropertyKey, never>; Returns: number
                           }
          }
          Enums: {
            "session_status": "waiting"|"active"|"closed","user_role": "participant"|"trainer"|"admin","xapi_status": "pending"|"sent"|"failed"
          }
          CompositeTypes: {
            [_ in never]: never
          }
        }
}

type DatabaseWithoutInternals = Omit<Database, '__InternalSupabase'>

type DefaultSchema = DatabaseWithoutInternals[Extract<keyof Database, "public">]

export type Tables<
  DefaultSchemaTableNameOrOptions extends
    | keyof (DefaultSchema["Tables"] & DefaultSchema["Views"])
    | { schema: keyof DatabaseWithoutInternals },
  TableName extends DefaultSchemaTableNameOrOptions extends {
    schema: keyof DatabaseWithoutInternals
  }
    ? keyof (DatabaseWithoutInternals[DefaultSchemaTableNameOrOptions["schema"]]["Tables"] &
        DatabaseWithoutInternals[DefaultSchemaTableNameOrOptions["schema"]]["Views"])
    : never = never
> = DefaultSchemaTableNameOrOptions extends { schema: keyof DatabaseWithoutInternals }
  ? (DatabaseWithoutInternals[DefaultSchemaTableNameOrOptions["schema"]]["Tables"] &
      DatabaseWithoutInternals[DefaultSchemaTableNameOrOptions["schema"]]["Views"])[TableName] extends {
      Row: infer R
    }
    ? R
    : never
  : DefaultSchemaTableNameOrOptions extends keyof (DefaultSchema["Tables"] & DefaultSchema["Views"])
  ? (DefaultSchema["Tables"] & DefaultSchema["Views"])[DefaultSchemaTableNameOrOptions] extends {
      Row: infer R
    }
    ? R
    : never
  : never

export type TablesInsert<
  DefaultSchemaTableNameOrOptions extends
    | keyof DefaultSchema["Tables"]
    | { schema: keyof DatabaseWithoutInternals },
  TableName extends DefaultSchemaTableNameOrOptions extends {
    schema: keyof DatabaseWithoutInternals
  }
    ? keyof DatabaseWithoutInternals[DefaultSchemaTableNameOrOptions["schema"]]["Tables"]
    : never = never
> = DefaultSchemaTableNameOrOptions extends { schema: keyof DatabaseWithoutInternals }
  ? DatabaseWithoutInternals[DefaultSchemaTableNameOrOptions["schema"]]["Tables"][TableName] extends {
      Insert: infer I
    }
    ? I
    : never
  : DefaultSchemaTableNameOrOptions extends keyof DefaultSchema["Tables"]
  ? DefaultSchema["Tables"][DefaultSchemaTableNameOrOptions] extends {
      Insert: infer I
    }
    ? I
    : never
  : never

export type TablesUpdate<
  DefaultSchemaTableNameOrOptions extends
    | keyof DefaultSchema["Tables"]
    | { schema: keyof DatabaseWithoutInternals },
  TableName extends DefaultSchemaTableNameOrOptions extends {
    schema: keyof DatabaseWithoutInternals
  }
    ? keyof DatabaseWithoutInternals[DefaultSchemaTableNameOrOptions["schema"]]["Tables"]
    : never = never
> = DefaultSchemaTableNameOrOptions extends { schema: keyof DatabaseWithoutInternals }
  ? DatabaseWithoutInternals[DefaultSchemaTableNameOrOptions["schema"]]["Tables"][TableName] extends {
      Update: infer U
    }
    ? U
    : never
  : DefaultSchemaTableNameOrOptions extends keyof DefaultSchema["Tables"]
  ? DefaultSchema["Tables"][DefaultSchemaTableNameOrOptions] extends {
      Update: infer U
    }
    ? U
    : never
  : never

export type Enums<
  DefaultSchemaEnumNameOrOptions extends
    | keyof DefaultSchema["Enums"]
    | { schema: keyof DatabaseWithoutInternals },
  EnumName extends DefaultSchemaEnumNameOrOptions extends {
    schema: keyof DatabaseWithoutInternals
  }
    ? keyof DatabaseWithoutInternals[DefaultSchemaEnumNameOrOptions["schema"]]["Enums"]
    : never = never
> = DefaultSchemaEnumNameOrOptions extends { schema: keyof DatabaseWithoutInternals }
  ? DatabaseWithoutInternals[DefaultSchemaEnumNameOrOptions["schema"]]["Enums"][EnumName]
  : DefaultSchemaEnumNameOrOptions extends keyof DefaultSchema["Enums"]
  ? DefaultSchema["Enums"][DefaultSchemaEnumNameOrOptions]
  : never

export type CompositeTypes<
  PublicCompositeTypeNameOrOptions extends
    | keyof DefaultSchema["CompositeTypes"]
    | { schema: keyof DatabaseWithoutInternals },
  CompositeTypeName extends PublicCompositeTypeNameOrOptions extends {
    schema: keyof DatabaseWithoutInternals
  }
    ? keyof DatabaseWithoutInternals[PublicCompositeTypeNameOrOptions["schema"]]["CompositeTypes"]
    : never = never
> = PublicCompositeTypeNameOrOptions extends { schema: keyof DatabaseWithoutInternals }
  ? DatabaseWithoutInternals[PublicCompositeTypeNameOrOptions["schema"]]["CompositeTypes"][CompositeTypeName]
  : PublicCompositeTypeNameOrOptions extends keyof DefaultSchema["CompositeTypes"]
  ? DefaultSchema["CompositeTypes"][PublicCompositeTypeNameOrOptions]
  : never

export const Constants = {
  "public": {
          Enums: {
            "session_status": ["waiting", "active", "closed"],"user_role": ["participant", "trainer", "admin"],"xapi_status": ["pending", "sent", "failed"]
          }
        }
} as const
